using System.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Data
{
    // Resultado de Guardar: respuesta del procedimiento y, si se guardó, el id del odontograma
    public record ResultadoGuardarOdontograma(ResultadoOdontograma Resultado, int? IdOdontograma)
    {
        public bool Exito => Resultado is ResultadoOdontograma.Creado or ResultadoOdontograma.Actualizado;
    }

    /*
        REPOSITORIO: OdontogramaADORepository
        DESCRIPCIÓN: Acceso a datos del odontograma (migración 004)
        PROCEDIMIENTOS: sp_guardar_odontograma, sp_obtener_odontograma,
                        sp_listar_odontogramas_por_paciente, sp_listar_catalogo_odontograma
        - Las marcas viajan en una sola llamada con el tipo de tabla dbo.TipoOdontogramaDetalle.
        - Si el procedimiento responde -1, el detalle de @p_mensaje_error va al log (nunca al usuario).
        - Después de guardar se registra en la bitácora quién guardó (BitacoraMovimientos no tiene
          columna de usuario, así que va en el detalle).
        - No valida las reglas: eso lo hace OdontogramaHelper.Validar en el controlador y, de nuevo,
          el procedimiento (respuesta -4). Aquí solo se normalizan los textos.
    */
    public class OdontogramaADORepository
    {
        public const string NombreTablaBitacora = "Odontogramas";
        private const string TipoDetalle = "dbo.TipoOdontogramaDetalle";

        private readonly string _connectionString;
        private readonly ILogger<OdontogramaADORepository> _logger;

        public OdontogramaADORepository(IConfiguration configuration, ILogger<OdontogramaADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta la cadena de conexión DefaultConnection");
            _logger = logger;
        }

        /*
            MÉTODO: Guardar
            DESCRIPCIÓN: Crea el odontograma del diagnóstico o, si ya existe y está dentro de las
                         24 horas, lo actualiza reemplazando todas sus marcas.
            PARÁMETROS: usuario = quién guarda, para la bitácora (ej. "Dra. Pérez (Doctor, id 3)")
            RETORNO: Creado / Actualizado con el id; DiagnosticoNoEncontrado, PlazoVencido,
                     DatosInvalidos o Error sin id. Las excepciones de conexión se propagan.
        */
        public ResultadoGuardarOdontograma Guardar(int idDiagnostico, string denticion, string? observaciones,
            IEnumerable<OdontogramaMarca> marcas, string usuario)
        {
            ArgumentNullException.ThrowIfNull(denticion);
            ArgumentNullException.ThrowIfNull(marcas);
            var normalizadas = OdontogramaHelper.NormalizarMarcas(marcas);

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_guardar_odontograma", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_diagnostico", SqlDbType.Int).Value = idDiagnostico;
            cmd.Parameters.Add("@p_denticion", SqlDbType.Char, 1).Value = denticion;
            cmd.Parameters.Add("@p_observaciones", SqlDbType.NVarChar, OdontogramaHelper.LargoMaximoObservaciones).Value =
                (object?)OdontogramaHelper.NormalizarTexto(observaciones) ?? DBNull.Value;
            cmd.Parameters.Add(new SqlParameter("@p_detalle", SqlDbType.Structured)
            {
                TypeName = TipoDetalle,
                Value = CrearTablaDetalle(normalizadas)
            });
            var paramId = cmd.Parameters.Add(new SqlParameter("@p_id_odontograma", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramRespuesta = cmd.Parameters.Add(new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var paramError = cmd.Parameters.Add(ErrorProcedimiento.CrearParametro());

            conexion.Open();
            cmd.ExecuteNonQuery();

            var respuesta = paramRespuesta.Value is int r ? r : (int?)null;
            var idOdontograma = paramId.Value is int id ? id : (int?)null;

            switch (respuesta)
            {
                case (int)ResultadoOdontograma.Creado:
                case (int)ResultadoOdontograma.Actualizado:
                    var resultado = (ResultadoOdontograma)respuesta.Value;
                    RegistrarBitacora(
                        resultado == ResultadoOdontograma.Creado ? "INSERT" : "UPDATE",
                        idOdontograma ?? 0,
                        DetalleBitacora(resultado, idOdontograma, idDiagnostico, denticion, normalizadas, usuario));
                    return new ResultadoGuardarOdontograma(resultado, idOdontograma);

                case (int)ResultadoOdontograma.DiagnosticoNoEncontrado:
                case (int)ResultadoOdontograma.PlazoVencido:
                case (int)ResultadoOdontograma.DatosInvalidos:
                    _logger.LogWarning("sp_guardar_odontograma devolvió {Respuesta} para el diagnóstico {IdDiagnostico}",
                        respuesta, idDiagnostico);
                    return new ResultadoGuardarOdontograma((ResultadoOdontograma)respuesta.Value, null);

                case (int)ResultadoOdontograma.Error:
                    _logger.LogError("sp_guardar_odontograma devolvió -1 para el diagnóstico {IdDiagnostico}: {MensajeError}",
                        idDiagnostico, ErrorProcedimiento.Leer(paramError));
                    return new ResultadoGuardarOdontograma(ResultadoOdontograma.Error, null);

                default:
                    _logger.LogWarning("sp_guardar_odontograma devolvió un código inesperado ({Respuesta}) para el diagnóstico {IdDiagnostico}",
                        respuesta?.ToString() ?? "NULL", idDiagnostico);
                    return new ResultadoGuardarOdontograma(ResultadoOdontograma.Error, null);
            }
        }

        public Odontograma? ObtenerPorId(int idOdontograma) => Obtener(idOdontograma, null);

        public Odontograma? ObtenerPorDiagnostico(int idDiagnostico) => Obtener(null, idDiagnostico);

        // Historial del paciente; el primero es el último odontograma (por fecha de la cita)
        public List<OdontogramaResumen> ListarPorPaciente(int idPaciente)
        {
            var lista = new List<OdontogramaResumen>();

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_listar_odontogramas_por_paciente", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_paciente", SqlDbType.Int).Value = idPaciente;
            conexion.Open();

            using var lector = cmd.ExecuteReader();
            while (lector.Read())
            {
                lista.Add(new OdontogramaResumen
                {
                    IdOdontograma = lector.GetInt32(lector.GetOrdinal("id_odontograma")),
                    IdDiagnostico = lector.GetInt32(lector.GetOrdinal("id_diagnostico")),
                    IdCita = lector.GetInt32(lector.GetOrdinal("id_cita")),
                    FechaCita = lector.GetDateTime(lector.GetOrdinal("fecha_cita")),
                    DoctorNombre = Texto(lector, "doctor_nombre"),
                    Denticion = lector.GetString(lector.GetOrdinal("denticion")),
                    FechaRegistro = lector.GetDateTime(lector.GetOrdinal("fecha_registro")),
                    FechaModificacion = FechaONull(lector, "fecha_modificacion"),
                    Editable = lector.GetBoolean(lector.GetOrdinal("editable")),
                    MarcasPorTratar = lector.GetInt32(lector.GetOrdinal("marcas_por_tratar")),
                    MarcasTratadas = lector.GetInt32(lector.GetOrdinal("marcas_tratadas"))
                });
            }
            return lista;
        }

        /*
            MÉTODO: ObtenerUltimoDePaciente
            DESCRIPCIÓN: Último odontograma del paciente (cita más reciente), con sus marcas.
                         Sirve para la ficha, el perfil y para precargar un odontograma nuevo.
            PARÁMETROS: excluirDiagnostico = no tomar el del diagnóstico que se está registrando
        */
        public Odontograma? ObtenerUltimoDePaciente(int idPaciente, int? excluirDiagnostico = null)
        {
            var ultimo = ListarPorPaciente(idPaciente).FirstOrDefault(o => o.IdDiagnostico != excluirDiagnostico);
            return ultimo is null ? null : ObtenerPorId(ultimo.IdOdontograma);
        }

        // Estados desde la base (OdontogramaHelper.Estados tiene la misma lista; una prueba verifica que coincidan)
        public List<EstadoOdontograma> ListarEstados()
        {
            var lista = new List<EstadoOdontograma>();

            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_listar_catalogo_odontograma", conexion) { CommandType = CommandType.StoredProcedure };
            conexion.Open();

            using var lector = cmd.ExecuteReader();
            while (lector.Read())
            {
                lista.Add(new EstadoOdontograma(
                    lector.GetString(lector.GetOrdinal("codigo_estado")),
                    lector.GetString(lector.GetOrdinal("nombre")),
                    lector.GetString(lector.GetOrdinal("ambito")),
                    Texto(lector, "situacion_fija")));
            }
            return lista;
        }

        // ---------- auxiliares ----------

        private Odontograma? Obtener(int? idOdontograma, int? idDiagnostico)
        {
            using var conexion = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("dbo.sp_obtener_odontograma", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@p_id_odontograma", SqlDbType.Int).Value = (object?)idOdontograma ?? DBNull.Value;
            cmd.Parameters.Add("@p_id_diagnostico", SqlDbType.Int).Value = (object?)idDiagnostico ?? DBNull.Value;
            conexion.Open();

            using var lector = cmd.ExecuteReader();
            if (!lector.Read()) return null;

            var odontograma = new Odontograma
            {
                IdOdontograma = lector.GetInt32(lector.GetOrdinal("id_odontograma")),
                IdDiagnostico = lector.GetInt32(lector.GetOrdinal("id_diagnostico")),
                Denticion = lector.GetString(lector.GetOrdinal("denticion")),
                Observaciones = Texto(lector, "observaciones"),
                FechaRegistro = lector.GetDateTime(lector.GetOrdinal("fecha_registro")),
                FechaModificacion = FechaONull(lector, "fecha_modificacion"),
                EditableHasta = lector.GetDateTime(lector.GetOrdinal("editable_hasta")),
                Editable = lector.GetBoolean(lector.GetOrdinal("editable")),
                IdCita = lector.GetInt32(lector.GetOrdinal("id_cita")),
                FechaCita = lector.GetDateTime(lector.GetOrdinal("fecha_cita")),
                IdPaciente = lector.GetInt32(lector.GetOrdinal("id_paciente")),
                PacienteNombre = Texto(lector, "paciente_nombre"),
                IdDoctor = lector.GetInt32(lector.GetOrdinal("id_doctor")),
                DoctorNombre = Texto(lector, "doctor_nombre")
            };

            if (lector.NextResult())
            {
                while (lector.Read())
                {
                    odontograma.Marcas.Add(new OdontogramaMarca
                    {
                        NumeroDiente = lector.GetByte(lector.GetOrdinal("numero_diente")),
                        Cara = Texto(lector, "cara"),
                        CodigoEstado = lector.GetString(lector.GetOrdinal("codigo_estado")),
                        Situacion = lector.GetString(lector.GetOrdinal("situacion")),
                        Nota = Texto(lector, "nota")
                    });
                }
            }
            return odontograma;
        }

        private static DataTable CrearTablaDetalle(IEnumerable<OdontogramaMarca> marcas)
        {
            // Mismo orden de columnas que dbo.TipoOdontogramaDetalle
            var tabla = new DataTable();
            tabla.Columns.Add("numero_diente", typeof(byte));
            tabla.Columns.Add("cara", typeof(string));
            tabla.Columns.Add("codigo_estado", typeof(string));
            tabla.Columns.Add("situacion", typeof(string));
            tabla.Columns.Add("nota", typeof(string));

            foreach (var m in marcas)
            {
                // Un número fuera de 0-255 no cabe en TINYINT: se envía 0, que no existe en el
                // catálogo y el procedimiento responde -4 en vez de fallar la conversión
                var diente = m.NumeroDiente is >= 0 and <= byte.MaxValue ? (byte)m.NumeroDiente : (byte)0;
                tabla.Rows.Add(diente, (object?)m.Cara ?? DBNull.Value, m.CodigoEstado ?? string.Empty,
                    m.Situacion ?? string.Empty, (object?)m.Nota ?? DBNull.Value);
            }
            return tabla;
        }

        private static string DetalleBitacora(ResultadoOdontograma resultado, int? idOdontograma, int idDiagnostico,
            string denticion, List<OdontogramaMarca> marcas, string usuario)
        {
            var accion = resultado == ResultadoOdontograma.Creado ? "creado" : "actualizado";
            var porTratar = marcas.Count(m => m.Situacion == OdontogramaSituacion.PorTratar);
            var tratadas = marcas.Count(m => m.Situacion == OdontogramaSituacion.Tratado);
            var quien = string.IsNullOrWhiteSpace(usuario) ? "(usuario desconocido)" : usuario.Trim();
            return $"Odontograma {idOdontograma} {accion} para el diagnóstico {idDiagnostico}: " +
                   $"dentición {OdontogramaHelper.NombreDenticion(denticion)}, {marcas.Count} marcas " +
                   $"({porTratar} por tratar, {tratadas} tratadas). Guardado por: {quien}.";
        }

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
                // El odontograma ya se guardó; un fallo de bitácora no debe mostrarse como error al usuario
                _logger.LogError(ex, "Error al registrar en bitácora: {Operacion} {Tabla} {Id}", operacion, NombreTablaBitacora, idRegistro);
            }
        }

        private static string? Texto(SqlDataReader lector, string columna)
        {
            var i = lector.GetOrdinal(columna);
            return lector.IsDBNull(i) ? null : lector.GetString(i);
        }

        private static DateTime? FechaONull(SqlDataReader lector, string columna)
        {
            var i = lector.GetOrdinal(columna);
            return lector.IsDBNull(i) ? null : lector.GetDateTime(i);
        }
    }
}
