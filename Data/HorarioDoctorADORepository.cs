using System.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: HorarioDoctorADORepository
        DESCRIPCIÓN: Franjas semanales de atención de los doctores (migraciones 008 y 009)
        PROCEDIMIENTOS: sp_listar_horarios_doctor, sp_guardar_horario_doctor, sp_eliminar_horario_doctor
        - El procedimiento valida el traslape dentro de su transacción; los mensajes para el usuario
          están en ResultadoHorarioMensajes.
        - Si el procedimiento responde -1, el detalle de @p_mensaje_error va al log (nunca al usuario).
    */
    public class HorarioDoctorADORepository
    {
        public const string NombreTablaBitacora = "HorariosDoctor";

        private readonly string _connectionString;
        private readonly ILogger<HorarioDoctorADORepository> _logger;

        public HorarioDoctorADORepository(IConfiguration configuration, ILogger<HorarioDoctorADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta la cadena de conexión DefaultConnection");
            _logger = logger;
        }

        // Franjas del doctor, de lunes a domingo y por hora de inicio
        public List<HorarioDoctor> ListarPorDoctor(int idDoctor)
        {
            var lista = new List<HorarioDoctor>();

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_listar_horarios_doctor", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_doctor", SqlDbType.Int).Value = idDoctor;
            conexion.Open();

            using var lector = cmd.ExecuteReader();
            while (lector.Read())
            {
                lista.Add(new HorarioDoctor
                {
                    Horario_id = lector.GetInt32(lector.GetOrdinal("id_horario")),
                    Doctor_id = lector.GetInt32(lector.GetOrdinal("id_doctor")),
                    Dia_semana = (DayOfWeek)lector.GetByte(lector.GetOrdinal("dia_semana")),
                    Hora_inicio = lector.GetTimeSpan(lector.GetOrdinal("hora_inicio")),
                    Hora_fin = lector.GetTimeSpan(lector.GetOrdinal("hora_fin"))
                });
            }
            return lista;
        }

        // Crea una franja; idHorario es el id nuevo (0 si no se creó)
        public ResultadoHorario Guardar(HorarioDoctor horario, out int idHorario)
        {
            idHorario = 0;

            // Valores que no caben en TINYINT o TIME; el resto lo valida el procedimiento
            if (!Enum.IsDefined(horario.Dia_semana) || !EsHoraDelDia(horario.Hora_inicio) || !EsHoraDelDia(horario.Hora_fin))
                return ResultadoHorario.DatosInvalidos;

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_guardar_horario_doctor", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_doctor", SqlDbType.Int).Value = horario.Doctor_id;
            cmd.Parameters.Add("@p_dia_semana", SqlDbType.TinyInt).Value = (byte)horario.Dia_semana;
            cmd.Parameters.Add("@p_hora_inicio", SqlDbType.Time).Value = horario.Hora_inicio;
            cmd.Parameters.Add("@p_hora_fin", SqlDbType.Time).Value = horario.Hora_fin;
            var paramId = cmd.Parameters.Add(new SqlParameter("@p_id_horario", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramRespuesta = cmd.Parameters.Add(new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramError = cmd.Parameters.Add(ErrorProcedimiento.CrearParametro());

            conexion.Open();
            cmd.ExecuteNonQuery();

            var respuesta = Convert.ToInt32(paramRespuesta.Value);
            if (respuesta == -1)
                _logger.LogError("sp_guardar_horario_doctor devolvió -1 para el doctor {IdDoctor}: {MensajeError}",
                    horario.Doctor_id, ErrorProcedimiento.Leer(paramError));

            var resultado = respuesta switch
            {
                1 => ResultadoHorario.Ok,
                0 => ResultadoHorario.Traslape,
                -2 => ResultadoHorario.DoctorNoDisponible,
                -3 => ResultadoHorario.DatosInvalidos,
                _ => ResultadoHorario.Error
            };

            if (resultado == ResultadoHorario.Ok)
            {
                idHorario = Convert.ToInt32(paramId.Value);
                RegistrarBitacora("INSERT", idHorario,
                    $"Insertó horario: ID={idHorario}, {Describir(horario.Doctor_id, horario.Dia_semana, horario.Hora_inicio, horario.Hora_fin)}");
            }
            return resultado;
        }

        // Elimina una franja: Ok, NoEncontrada o Error
        public ResultadoHorario Eliminar(int idHorario)
        {
            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_eliminar_horario_doctor", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_horario", SqlDbType.Int).Value = idHorario;
            var paramRespuesta = cmd.Parameters.Add(new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramError = cmd.Parameters.Add(ErrorProcedimiento.CrearParametro());
            // Datos de la franja eliminada, para que la bitácora diga qué se borró
            var paramDoctor = cmd.Parameters.Add(new SqlParameter("@p_id_doctor", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramDia = cmd.Parameters.Add(new SqlParameter("@p_dia_semana", SqlDbType.TinyInt) { Direction = ParameterDirection.Output });
            var paramInicio = cmd.Parameters.Add(new SqlParameter("@p_hora_inicio", SqlDbType.Time) { Direction = ParameterDirection.Output });
            var paramFin = cmd.Parameters.Add(new SqlParameter("@p_hora_fin", SqlDbType.Time) { Direction = ParameterDirection.Output });

            conexion.Open();
            cmd.ExecuteNonQuery();

            switch (Convert.ToInt32(paramRespuesta.Value))
            {
                case 1:
                    RegistrarBitacora("DELETE", idHorario,
                        $"Eliminó horario: ID={idHorario}, " +
                        Describir((int)paramDoctor.Value, (DayOfWeek)(byte)paramDia.Value, (TimeSpan)paramInicio.Value, (TimeSpan)paramFin.Value));
                    return ResultadoHorario.Ok;

                case -2:
                    return ResultadoHorario.NoEncontrada;

                default:
                    _logger.LogError("sp_eliminar_horario_doctor devolvió un error para el horario {IdHorario}: {MensajeError}",
                        idHorario, ErrorProcedimiento.Leer(paramError));
                    return ResultadoHorario.Error;
            }
        }

        private static bool EsHoraDelDia(TimeSpan hora) => hora >= TimeSpan.Zero && hora < TimeSpan.FromDays(1);

        // Día como número (0 = domingo), igual que en la tabla
        private static string Describir(int idDoctor, DayOfWeek dia, TimeSpan inicio, TimeSpan fin) =>
            $@"Doctor={idDoctor}, Día={(int)dia}, Horas={inicio:hh\:mm}-{fin:hh\:mm}";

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
