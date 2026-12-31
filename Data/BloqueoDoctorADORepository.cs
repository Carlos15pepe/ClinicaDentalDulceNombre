using System.Data;
using System.Data.SqlTypes;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: BloqueoDoctorADORepository
        DESCRIPCIÓN: Bloqueos de los doctores y de toda la clínica (migraciones 008, 010 y 011)
        PROCEDIMIENTOS: sp_listar_bloqueos_doctor, sp_guardar_bloqueo_doctor, sp_eliminar_bloqueo_doctor,
                        sp_listar_citas_afectadas_bloqueo
        - El procedimiento valida el traslape dentro de su transacción; los mensajes para el usuario
          están en ResultadoBloqueoMensajes.
        - No valida permisos: eso lo hace DoctorADOController.
        - Si el procedimiento responde -1, el detalle de @p_mensaje_error va al log (nunca al usuario).
        - La bitácora no incluye el motivo: puede ser personal y la bitácora la ve todo el personal.
    */
    public class BloqueoDoctorADORepository
    {
        public const string NombreTablaBitacora = "BloqueosDoctor";

        private readonly string _connectionString;
        private readonly ILogger<BloqueoDoctorADORepository> _logger;

        public BloqueoDoctorADORepository(IConfiguration configuration, ILogger<BloqueoDoctorADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta la cadena de conexión DefaultConnection");
            _logger = logger;
        }

        // Bloqueos del doctor y de toda la clínica: vigentes y futuros del más próximo al más lejano,
        // y al final los finalizados
        public List<BloqueoDoctor> ListarPorDoctor(int idDoctor)
        {
            var lista = new List<BloqueoDoctor>();

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_listar_bloqueos_doctor", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_doctor", SqlDbType.Int).Value = idDoctor;
            conexion.Open();

            using var lector = cmd.ExecuteReader();
            var columnaDoctor = lector.GetOrdinal("id_doctor");
            while (lector.Read())
            {
                lista.Add(new BloqueoDoctor
                {
                    Bloqueo_id = lector.GetInt32(lector.GetOrdinal("id_bloqueo")),
                    Doctor_id = lector.IsDBNull(columnaDoctor) ? null : lector.GetInt32(columnaDoctor),
                    Fecha_hora_inicio = lector.GetDateTime(lector.GetOrdinal("fecha_hora_inicio")),
                    Fecha_hora_fin = lector.GetDateTime(lector.GetOrdinal("fecha_hora_fin")),
                    Motivo = lector.GetString(lector.GetOrdinal("motivo")),
                    Finalizado = lector.GetBoolean(lector.GetOrdinal("finalizado"))
                });
            }
            return lista;
        }

        // Crea un bloqueo (Doctor_id null = toda la clínica); idBloqueo es el id nuevo (0 si no se creó)
        public ResultadoBloqueo Guardar(BloqueoDoctor bloqueo, out int idBloqueo)
        {
            idBloqueo = 0;

            // Valores que no caben en DATETIME o en la columna; el resto lo valida el procedimiento
            if (bloqueo.Fecha_hora_inicio < SqlDateTime.MinValue.Value || bloqueo.Fecha_hora_fin < SqlDateTime.MinValue.Value)
                return ResultadoBloqueo.FechasInvalidas;
            var motivo = bloqueo.Motivo?.Trim() ?? string.Empty;
            if (motivo.Length > BloqueoDoctor.LargoMaximoMotivo)
                return ResultadoBloqueo.MotivoInvalido;

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_guardar_bloqueo_doctor", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_doctor", SqlDbType.Int).Value = (object?)bloqueo.Doctor_id ?? DBNull.Value;
            cmd.Parameters.Add("@p_fecha_hora_inicio", SqlDbType.DateTime).Value = bloqueo.Fecha_hora_inicio;
            cmd.Parameters.Add("@p_fecha_hora_fin", SqlDbType.DateTime).Value = bloqueo.Fecha_hora_fin;
            cmd.Parameters.Add("@p_motivo", SqlDbType.NVarChar, BloqueoDoctor.LargoMaximoMotivo).Value = motivo;
            var paramId = cmd.Parameters.Add(new SqlParameter("@p_id_bloqueo", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramRespuesta = cmd.Parameters.Add(new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramError = cmd.Parameters.Add(ErrorProcedimiento.CrearParametro());

            conexion.Open();
            cmd.ExecuteNonQuery();

            var respuesta = Convert.ToInt32(paramRespuesta.Value);
            if (respuesta == -1)
                _logger.LogError("sp_guardar_bloqueo_doctor devolvió -1 para el doctor {IdDoctor}: {MensajeError}",
                    bloqueo.Doctor_id, ErrorProcedimiento.Leer(paramError));

            var resultado = respuesta switch
            {
                1 => ResultadoBloqueo.Ok,
                0 => ResultadoBloqueo.Traslape,
                -2 => ResultadoBloqueo.DoctorNoDisponible,
                -3 => ResultadoBloqueo.FechasInvalidas,
                -4 => ResultadoBloqueo.MotivoInvalido,
                _ => ResultadoBloqueo.Error
            };

            if (resultado == ResultadoBloqueo.Ok)
            {
                idBloqueo = Convert.ToInt32(paramId.Value);
                RegistrarBitacora("INSERT", idBloqueo,
                    $"Insertó bloqueo: ID={idBloqueo}, {Describir(bloqueo.Doctor_id, bloqueo.Fecha_hora_inicio, bloqueo.Fecha_hora_fin)}");
            }
            return resultado;
        }

        // Elimina un bloqueo: Ok, NoEncontrado o Error
        public ResultadoBloqueo Eliminar(int idBloqueo)
        {
            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_eliminar_bloqueo_doctor", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_bloqueo", SqlDbType.Int).Value = idBloqueo;
            var paramRespuesta = cmd.Parameters.Add(new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramError = cmd.Parameters.Add(ErrorProcedimiento.CrearParametro());
            // Datos del bloqueo eliminado, para que la bitácora diga qué se borró
            var paramDoctor = cmd.Parameters.Add(new SqlParameter("@p_id_doctor", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramInicio = cmd.Parameters.Add(new SqlParameter("@p_fecha_hora_inicio", SqlDbType.DateTime) { Direction = ParameterDirection.Output });
            var paramFin = cmd.Parameters.Add(new SqlParameter("@p_fecha_hora_fin", SqlDbType.DateTime) { Direction = ParameterDirection.Output });

            conexion.Open();
            cmd.ExecuteNonQuery();

            switch (Convert.ToInt32(paramRespuesta.Value))
            {
                case 1:
                    RegistrarBitacora("DELETE", idBloqueo,
                        $"Eliminó bloqueo: ID={idBloqueo}, " +
                        Describir(paramDoctor.Value as int?, (DateTime)paramInicio.Value, (DateTime)paramFin.Value));
                    return ResultadoBloqueo.Ok;

                case -2:
                    return ResultadoBloqueo.NoEncontrado;

                default:
                    _logger.LogError("sp_eliminar_bloqueo_doctor devolvió un error para el bloqueo {IdBloqueo}: {MensajeError}",
                        idBloqueo, ErrorProcedimiento.Leer(paramError));
                    return ResultadoBloqueo.Error;
            }
        }

        // Citas activas, que no han terminado, que se cruzan con un bloqueo guardado (migración 011).
        // Solo llena los datos que muestra el aviso
        public List<Cita> ListarCitasAfectadas(int idBloqueo)
        {
            var lista = new List<Cita>();

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_listar_citas_afectadas_bloqueo", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_bloqueo", SqlDbType.Int).Value = idBloqueo;
            conexion.Open();

            using var lector = cmd.ExecuteReader();
            while (lector.Read())
            {
                lista.Add(new Cita
                {
                    Cita_id = Convert.ToInt32(lector["cita_id"]),
                    Paciente_id = Convert.ToInt32(lector["paciente_id"]),
                    Doctor_id = Convert.ToInt32(lector["doctor_id"]),
                    Fecha_hora = Convert.ToDateTime(lector["fecha_hora"]),
                    Duracion_minutos = Convert.ToInt32(lector["duracion_minutos"]),
                    Estado = lector["estado"].ToString(),
                    Paciente_nombre = lector["paciente_nombre"].ToString(),
                    Doctor_nombre = lector["doctor_nombre"].ToString()
                });
            }
            return lista;
        }

        private static string Describir(int? idDoctor, DateTime inicio, DateTime fin) =>
            $"Doctor={idDoctor?.ToString() ?? "toda la clínica"}, Inicio={inicio:dd/MM/yyyy HH:mm}, Fin={fin:dd/MM/yyyy HH:mm}";

        private void RegistrarBitacora(string operacion, int idRegistro, string detalle)
        {
            try
            {
                using var conexion = new SqlConnection(_connectionString);
                using var cmd = new SqlCommand(
                    @"INSERT INTO BitacoraMovimientos
                     (fecha_movimiento, tipoOperacion, nombre_tabla, id_registro_afectado, detalle)
                     VALUES
                     (dbo.fn_ahora_costa_rica(), @operacion, @tabla, @id, @detalle)", conexion);
                cmd.Parameters.AddWithValue("@operacion", operacion);
                cmd.Parameters.AddWithValue("@tabla", NombreTablaBitacora);
                cmd.Parameters.AddWithValue("@id", idRegistro);
                cmd.Parameters.AddWithValue("@detalle", detalle);
                conexion.Open();
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                // El cambio ya se guardó; un fallo de bitácora no debe mostrarse como error al usuario
                _logger.LogError(ex, "Error al registrar en bitácora: {Operacion} {Tabla} {Id}", operacion, NombreTablaBitacora, idRegistro);
            }
        }
    }
}
