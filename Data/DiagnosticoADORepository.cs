using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: DiagnosticoADORepository
        DESCRIPCIÓN: Maneja todas las operaciones relacionadas con la gestión de diagnósticos dentales
        FUNCIONALIDADES: CRUD de diagnósticos, relación con citas, tratamientos y reportes
        ALCANCE: Proporciona servicios completos para el sistema de diagnósticos médicos
    */
    public class DiagnosticoADORepository
    {
        // Cadena de conexión a la base de datos
        private readonly string _connectionString;
        private readonly ILogger<DiagnosticoADORepository> _logger;

        // Código de error general de sp_guardar_diagnostico / sp_actualizar_diagnostico
        // (en estos procedimientos -1 significa "la cita no existe"); el detalle viene en @p_mensaje_error
        private const int ErrorGeneralSp = -99;

        /*
            CONSTRUCTOR: Inicializa la conexión a la base de datos
            CONFIGURACIÓN: Obtiene connection string desde appsettings.json
        */
        public DiagnosticoADORepository(IConfiguration configuration, ILogger<DiagnosticoADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        /*
            MÉTODO: GetAll
            DESCRIPCIÓN: Obtiene todos los diagnósticos del sistema con información relacionada
            FUNCIONALIDAD: Incluye nombres de paciente, doctor, tratamiento y detalles de cita
            USO: Para vistas de administración que requieren información completa de diagnósticos
        */
        public List<Diagnostico> GetAll()
        {
            var lista = new List<Diagnostico>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_diagnosticos", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Diagnostico
                            {
                                IdDiagnostico = Convert.ToInt32(reader["id_diagnostico"]),
                                IdCita = Convert.ToInt32(reader["id_cita"]),
                                IdPaciente = Convert.ToInt32(reader["id_paciente"]),
                                IdDoctor = Convert.ToInt32(reader["id_doctor"]),
                                IdTratamiento = reader["id_tratamiento"] != DBNull.Value ? Convert.ToInt32(reader["id_tratamiento"]) : null,
                                Comentario = reader["comentario"]?.ToString(),
                                Costo = reader["costo"] != DBNull.Value ? Convert.ToDecimal(reader["costo"]) : null,
                                FechaDiagnostico = Convert.ToDateTime(reader["fecha_diagnostico"]),
                                PacienteNombre = reader["paciente_nombre"]?.ToString(),
                                DoctorNombre = reader["doctor_nombre"]?.ToString(),
                                DoctorEspecialidad = reader["doctor_especialidad"]?.ToString(),
                                TratamientoNombre = reader["tratamiento_nombre"]?.ToString(),
                                CitaFecha = Convert.ToDateTime(reader["cita_fecha"]).ToString("dd/MM/yyyy HH:mm"),
                                CitaMotivo = reader["cita_motivo"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetAll: {ex.Message}");
                throw;
            }
            return lista;
        }

        /*
            MÉTODO: GetById
            DESCRIPCIÓN: Obtiene un diagnóstico específico por su ID
            VALIDACIÓN: Retorna null si el diagnóstico no existe
            USO: Para visualizar detalles completos de un diagnóstico
        */
        public Diagnostico? GetById(int id)
        {
            Diagnostico? diagnostico = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_diagnostico_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            diagnostico = new Diagnostico
                            {
                                IdDiagnostico = Convert.ToInt32(reader["id_diagnostico"]),
                                IdCita = Convert.ToInt32(reader["id_cita"]),
                                IdPaciente = Convert.ToInt32(reader["id_paciente"]),
                                IdDoctor = Convert.ToInt32(reader["id_doctor"]),
                                IdTratamiento = reader["id_tratamiento"] != DBNull.Value ? Convert.ToInt32(reader["id_tratamiento"]) : null,
                                Comentario = reader["comentario"]?.ToString(),
                                Costo = reader["costo"] != DBNull.Value ? Convert.ToDecimal(reader["costo"]) : null,
                                FechaDiagnostico = Convert.ToDateTime(reader["fecha_diagnostico"]),
                                PacienteNombre = reader["paciente_nombre"]?.ToString(),
                                DoctorNombre = reader["doctor_nombre"]?.ToString(),
                                DoctorEspecialidad = reader["doctor_especialidad"]?.ToString(),
                                TratamientoNombre = reader["tratamiento_nombre"]?.ToString(),
                                CitaFecha = Convert.ToDateTime(reader["cita_fecha"]).ToString("dd/MM/yyyy HH:mm"),
                                CitaMotivo = reader["cita_motivo"]?.ToString()
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetById: {ex.Message}");
                throw;
            }
            return diagnostico;
        }

        /*
            MÉTODO: Insert
            DESCRIPCIÓN: Crea un nuevo diagnóstico en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de crear
            VALIDACIÓN: Usa transacciones para garantizar integridad de datos
            FUNCIONALIDAD: Maneja relaciones con citas, pacientes y tratamientos
        */
        public int Insert(Diagnostico diagnostico)
        {
            SqlConnection conn = null;
            SqlTransaction transaction = null;

            try
            {
                conn = new SqlConnection(_connectionString);
                conn.Open();
                transaction = conn.BeginTransaction();

                using (SqlCommand cmd = new SqlCommand("sp_guardar_diagnostico", conn, transaction))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@p_id_cita", diagnostico.IdCita);
                    cmd.Parameters.AddWithValue("@p_id_paciente", diagnostico.IdPaciente);
                    cmd.Parameters.AddWithValue("@p_id_doctor", diagnostico.IdDoctor);
                    cmd.Parameters.AddWithValue("@p_id_tratamiento", diagnostico.IdTratamiento ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_comentario", diagnostico.Comentario ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_costo", diagnostico.Costo ?? (object)DBNull.Value);
                    // @p_imagen ya no se envía (DEFAULT NULL): la imagen del diagnóstico se quitó y la
                    // columna Diagnosticos.imagen queda sin uso hasta una migración futura.

                    SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(pRespuesta);
                    SqlParameter pMensajeError = ErrorProcedimiento.CrearParametro();
                    cmd.Parameters.Add(pMensajeError);

                    cmd.ExecuteNonQuery();

                    int respuesta = Convert.ToInt32(pRespuesta.Value);
                    if (respuesta == ErrorGeneralSp)
                        _logger.LogError("sp_guardar_diagnostico devolvió {Respuesta} para la cita {IdCita}: {MensajeError}",
                            respuesta, diagnostico.IdCita, ErrorProcedimiento.Leer(pMensajeError));

                    if (respuesta == 1)
                    {
                        int newId = ObtenerUltimoDiagnosticoId(conn, transaction, diagnostico.IdCita);

                        if (newId > 0)
                        {
                            string detalle = $"Insertó diagnóstico: ID={newId}, Cita={diagnostico.IdCita}, Paciente={diagnostico.IdPaciente}";
                            RegistrarBitacora("INSERT", "diagnostico", newId, detalle);

                            transaction.Commit();
                            return newId;
                        }
                        else
                        {
                            transaction.Commit();
                            return 1;
                        }
                    }
                    else
                    {
                        transaction.Rollback();
                        return 0;
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                transaction?.Rollback();
                Debug.WriteLine($"Error SQL en Insert: {sqlEx.Message}");
                throw new Exception($"Error de base de datos al crear diagnóstico: {sqlEx.Message}", sqlEx);
            }
            catch (Exception ex)
            {
                transaction?.Rollback();
                Debug.WriteLine($"Error GENERAL en Insert: {ex.Message}");
                throw new Exception($"Error al crear diagnóstico: {ex.Message}", ex);
            }
            finally
            {
                transaction?.Dispose();
                conn?.Close();
                conn?.Dispose();
            }
        }

        /*
            MÉTODO: Update
            DESCRIPCIÓN: Actualiza un diagnóstico existente en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de actualizar
            VALIDACIÓN: Maneja códigos de respuesta del stored procedure para diferentes escenarios
        */
        public bool Update(Diagnostico diagnostico)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_actualizar_diagnostico", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@p_id_diagnostico", diagnostico.IdDiagnostico);
                    cmd.Parameters.AddWithValue("@p_id_cita", diagnostico.IdCita);
                    cmd.Parameters.AddWithValue("@p_id_paciente", diagnostico.IdPaciente);
                    cmd.Parameters.AddWithValue("@p_id_doctor", diagnostico.IdDoctor);
                    cmd.Parameters.AddWithValue("@p_id_tratamiento", diagnostico.IdTratamiento ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_comentario", diagnostico.Comentario ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_costo", diagnostico.Costo ?? (object)DBNull.Value);
                    // @p_imagen ya no se envía (DEFAULT NULL): la imagen del diagnóstico se quitó y la
                    // columna Diagnosticos.imagen queda sin uso hasta una migración futura.

                    SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(pRespuesta);
                    SqlParameter pMensajeError = ErrorProcedimiento.CrearParametro();
                    cmd.Parameters.Add(pMensajeError);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    int respuesta = Convert.ToInt32(pRespuesta.Value);
                    if (respuesta == ErrorGeneralSp)
                        _logger.LogError("sp_actualizar_diagnostico devolvió {Respuesta} para el diagnóstico {Id}: {MensajeError}",
                            respuesta, diagnostico.IdDiagnostico, ErrorProcedimiento.Leer(pMensajeError));

                    if (respuesta == 1)
                    {
                        string detalle = $"Actualizó diagnóstico: ID={diagnostico.IdDiagnostico}, Cita={diagnostico.IdCita}, Paciente={diagnostico.IdPaciente}";
                        RegistrarBitacora("UPDATE", "diagnostico", diagnostico.IdDiagnostico, detalle);
                        return true;
                    }
                    return false;
                }
            }
            catch (SqlException sqlEx)
            {
                Debug.WriteLine($"Error SQL en Update: {sqlEx.Message}");
                throw new Exception($"Error de base de datos al actualizar diagnóstico: {sqlEx.Message}", sqlEx);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error GENERAL en Update: {ex.Message}");
                throw new Exception($"Error al actualizar diagnóstico: {ex.Message}", ex);
            }
        }

        /*
            MÉTODO: ExisteDiagnosticoParaCita
            DESCRIPCIÓN: Verifica si ya existe un diagnóstico para una cita específica
            USO: Para prevenir duplicados y validar antes de crear nuevos diagnósticos
        */
        public bool ExisteDiagnosticoParaCita(int idCita)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT COUNT(1) FROM Diagnosticos WHERE id_cita = @idCita", conn))
                {
                    cmd.Parameters.AddWithValue("@idCita", idCita);
                    conn.Open();
                    int count = Convert.ToInt32(cmd.ExecuteScalar());
                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en ExisteDiagnosticoParaCita: {ex.Message}");
                return false;
            }
        }

        /*
            MÉTODO: GetByCitaId
            DESCRIPCIÓN: Obtiene un diagnóstico específico por el ID de la cita relacionada
            USO: Para recuperar diagnósticos cuando se conoce la cita pero no el ID del diagnóstico
        */
        public Diagnostico? GetByCitaId(int idCita)
        {
            Diagnostico? diagnostico = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT * FROM Diagnosticos WHERE id_cita = @idCita", conn))
                {
                    cmd.Parameters.AddWithValue("@idCita", idCita);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            diagnostico = new Diagnostico
                            {
                                IdDiagnostico = Convert.ToInt32(reader["id_diagnostico"]),
                                IdCita = Convert.ToInt32(reader["id_cita"]),
                                IdPaciente = Convert.ToInt32(reader["id_paciente"]),
                                IdDoctor = Convert.ToInt32(reader["id_doctor"]),
                                IdTratamiento = reader["id_tratamiento"] != DBNull.Value ? Convert.ToInt32(reader["id_tratamiento"]) : null,
                                Comentario = reader["comentario"]?.ToString(),
                                Costo = reader["costo"] != DBNull.Value ? Convert.ToDecimal(reader["costo"]) : null,
                                FechaDiagnostico = Convert.ToDateTime(reader["fecha_diagnostico"])
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetByCitaId: {ex.Message}");
            }
            return diagnostico;
        }

        /*
            MÉTODO: GetCitaById
            DESCRIPCIÓN: Obtiene los datos completos de una cita por su ID
            USO: Para pre-cargar información de cita al crear un diagnóstico
        */
        public dynamic? GetCitaById(int idCita)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT 
                        c.id_cita,
                        c.id_paciente,
                        c.id_doctor, 
                        p.nombre as paciente_nombre,
                        d.nombre as doctor_nombre,
                        d.especialidad as doctor_especialidad
                      FROM Citas c
                      INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
                      INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
                      WHERE c.id_cita = @idCita", conn))
                {
                    cmd.Parameters.AddWithValue("@idCita", idCita);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var cita = new
                            {
                                cita_id = Convert.ToInt32(reader["id_cita"]),
                                paciente_id = Convert.ToInt32(reader["id_paciente"]),
                                doctor_id = Convert.ToInt32(reader["id_doctor"]),
                                paciente_nombre = reader["paciente_nombre"]?.ToString(),
                                doctor_nombre = reader["doctor_nombre"]?.ToString(),
                                doctor_especialidad = reader["doctor_especialidad"]?.ToString()
                            };
                            return cita;
                        }
                        else
                        {
                            return null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetCitaById: {ex.Message}");
                return null;
            }
        }

        /*
            MÉTODO: GetCitasCompletadas
            DESCRIPCIÓN: Obtiene lista de citas completadas para asociar diagnósticos
            USO: Para dropdowns en formularios de creación de diagnósticos
        */
        public List<dynamic> GetCitasCompletadas()
        {
            var citas = new List<dynamic>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_citas_completadas", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            citas.Add(new
                            {
                                cita_id = Convert.ToInt32(reader["cita_id"]),
                                paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                motivo = reader["motivo"]?.ToString(),
                                paciente_nombre = reader["paciente_nombre"]?.ToString(),
                                doctor_nombre = reader["doctor_nombre"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetCitasCompletadas: {ex.Message}");
            }
            return citas;
        }

        /*
            MÉTODO: GetTratamientosActivos
            DESCRIPCIÓN: Obtiene lista de tratamientos activos del sistema
            USO: Para dropdowns en formularios de diagnóstico
        */
        public List<dynamic> GetTratamientosActivos()
        {
            var tratamientos = new List<dynamic>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_tratamientos_activos", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tratamientos.Add(new
                            {
                                tratamiento_id = Convert.ToInt32(reader["tratamiento_id"]),
                                nombre = reader["nombre"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetTratamientosActivos: {ex.Message}");
            }
            return tratamientos;
        }

        /*
            MÉTODO: GetDiagnosticosPorRangoFechas
            DESCRIPCIÓN: Obtiene diagnósticos dentro de un rango de fechas específico
            USO: Para reportes y análisis de actividad diagnóstica por período
        */
        public List<Diagnostico> GetDiagnosticosPorRangoFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            var lista = new List<Diagnostico>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_diagnosticos_por_rango_fechas", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_fecha_inicio", fechaInicio.Date);
                    cmd.Parameters.AddWithValue("@p_fecha_fin", fechaFin.Date);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Diagnostico
                            {
                                IdDiagnostico = Convert.ToInt32(reader["id_diagnostico"]),
                                IdCita = Convert.ToInt32(reader["id_cita"]),
                                IdPaciente = Convert.ToInt32(reader["id_paciente"]),
                                IdDoctor = Convert.ToInt32(reader["id_doctor"]),
                                IdTratamiento = reader["id_tratamiento"] != DBNull.Value ? Convert.ToInt32(reader["id_tratamiento"]) : null,
                                Comentario = reader["comentario"]?.ToString(),
                                Costo = reader["costo"] != DBNull.Value ? Convert.ToDecimal(reader["costo"]) : null,
                                FechaDiagnostico = Convert.ToDateTime(reader["fecha_diagnostico"]),
                                PacienteNombre = reader["paciente_nombre"]?.ToString(),
                                DoctorNombre = reader["doctor_nombre"]?.ToString(),
                                DoctorEspecialidad = reader["doctor_especialidad"]?.ToString(),
                                TratamientoNombre = reader["tratamiento_nombre"]?.ToString(),
                                CitaFecha = Convert.ToDateTime(reader["cita_fecha"]).ToString("dd/MM/yyyy HH:mm"),
                                CitaMotivo = reader["cita_motivo"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetDiagnosticosPorRangoFechas: {ex.Message}");
                throw;
            }
            return lista;
        }

        /*
            MÉTODO: GetDiagnosticosPorPaciente
            DESCRIPCIÓN: Obtiene todos los diagnósticos de un paciente específico
            USO: Para historial médico completo del paciente
        */
        public List<Diagnostico> GetDiagnosticosPorPaciente(int idPaciente)
        {
            var lista = new List<Diagnostico>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_diagnosticos_por_paciente", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_id_paciente", idPaciente);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Diagnostico
                            {
                                IdDiagnostico = Convert.ToInt32(reader["id_diagnostico"]),
                                IdCita = Convert.ToInt32(reader["id_cita"]),
                                IdPaciente = Convert.ToInt32(reader["id_paciente"]),
                                IdDoctor = Convert.ToInt32(reader["id_doctor"]),
                                IdTratamiento = reader["id_tratamiento"] != DBNull.Value ? Convert.ToInt32(reader["id_tratamiento"]) : null,
                                Comentario = reader["comentario"]?.ToString(),
                                Costo = reader["costo"] != DBNull.Value ? Convert.ToDecimal(reader["costo"]) : null,
                                FechaDiagnostico = Convert.ToDateTime(reader["fecha_diagnostico"]),
                                PacienteNombre = reader["paciente_nombre"]?.ToString(),
                                DoctorNombre = reader["doctor_nombre"]?.ToString(),
                                DoctorEspecialidad = reader["doctor_especialidad"]?.ToString(),
                                TratamientoNombre = reader["tratamiento_nombre"]?.ToString(),
                                CitaFecha = Convert.ToDateTime(reader["cita_fecha"]).ToString("dd/MM/yyyy HH:mm"),
                                CitaMotivo = reader["cita_motivo"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetDiagnosticosPorPaciente: {ex.Message}");
                throw;
            }
            return lista;
        }

        /*
            MÉTODO: GetDiagnosticosPorNombrePaciente
            DESCRIPCIÓN: Obtiene diagnósticos filtrados por nombre del paciente
            USO: Para búsquedas flexibles en el sistema de diagnósticos
        */
        public List<Diagnostico> GetDiagnosticosPorNombrePaciente(string nombrePaciente)
        {
            var lista = new List<Diagnostico>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_diagnosticos_por_nombre_paciente", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@NombrePaciente", nombrePaciente);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Diagnostico
                            {
                                IdDiagnostico = Convert.ToInt32(reader["id_diagnostico"]),
                                IdCita = Convert.ToInt32(reader["id_cita"]),
                                IdPaciente = Convert.ToInt32(reader["id_paciente"]),
                                IdDoctor = Convert.ToInt32(reader["id_doctor"]),
                                IdTratamiento = reader["id_tratamiento"] != DBNull.Value ? Convert.ToInt32(reader["id_tratamiento"]) : null,
                                Comentario = reader["comentario"]?.ToString(),
                                Costo = reader["costo"] != DBNull.Value ? Convert.ToDecimal(reader["costo"]) : null,
                                FechaDiagnostico = Convert.ToDateTime(reader["fecha_diagnostico"]),
                                PacienteNombre = reader["paciente_nombre"]?.ToString(),
                                DoctorNombre = reader["doctor_nombre"]?.ToString(),
                                DoctorEspecialidad = reader["doctor_especialidad"]?.ToString(),
                                TratamientoNombre = reader["tratamiento_nombre"]?.ToString(),
                                CitaFecha = Convert.ToDateTime(reader["cita_fecha"]).ToString("dd/MM/yyyy HH:mm"),
                                CitaMotivo = reader["cita_motivo"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetDiagnosticosPorNombrePaciente: {ex.Message}");
                throw;
            }
            return lista;
        }

        /*
            MÉTODO PRIVADO: ObtenerUltimoDiagnosticoId
            DESCRIPCIÓN: Obtiene el ID del último diagnóstico creado para una cita
            USO: Para recuperar el ID después de una inserción exitosa
        */
        private int ObtenerUltimoDiagnosticoId(SqlConnection conn, SqlTransaction transaction, int idCita)
        {
            try
            {
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT id_diagnostico FROM Diagnosticos WHERE id_cita = @idCita", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@idCita", idCita);
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        return Convert.ToInt32(result);
                    }
                    else
                    {
                        return 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al obtener último ID: {ex.Message}");
                return 0;
            }
        }

        /*
            MÉTODO PRIVADO: RegistrarBitacora
            DESCRIPCIÓN: Registra automáticamente operaciones en la bitácora del sistema
            AUDITORÍA: Proporciona trazabilidad completa de todas las operaciones
        */
        private void RegistrarBitacora(string operacion, string tabla, int idRegistro, string detalle)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    @"INSERT INTO BitacoraMovimientos 
                     (fecha_movimiento, tipoOperacion, nombre_tabla, id_registro_afectado, detalle)
                     VALUES 
                     (dbo.fn_ahora_costa_rica(), @operacion, @tabla, @id, @detalle)", conn))
                {
                    cmd.Parameters.AddWithValue("@operacion", operacion);
                    cmd.Parameters.AddWithValue("@tabla", tabla);
                    cmd.Parameters.AddWithValue("@id", idRegistro);
                    cmd.Parameters.AddWithValue("@detalle", detalle);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al registrar bitácora: {ex.Message}");
            }
        }
    }
}