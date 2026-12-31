using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    // Repositorio para el sistema de citas - Creado por Carlos Rodriguez
    //   Gestión completa de la agenda y citas dentales
    //  Verificación de disponibilidad y auditoría automática
    // 
    public class CitaADORepository
    {
        private readonly string _connectionString;
        private readonly ILogger<CitaADORepository> _logger;

        // Inicializamos la conexión a la base de datos
        // Obtenemos la cadena de conexión desde la configuración
        public CitaADORepository(IConfiguration configuration, ILogger<CitaADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // Obtiene todas las citas del sistema con información completa
        // Incluye nombres de pacientes, doctores y especialidades
        public List<Cita> GetAll()
        {
            var lista = new List<Cita>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_citas", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Cita
                            {
                                Cita_id = Convert.ToInt32(reader["cita_id"]),
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                Motivo = reader["motivo"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Duracion_minutos = Convert.ToInt32(reader["duracion_minutos"]),
                                Paciente_nombre = reader["paciente_nombre"].ToString(),
                                Doctor_nombre = reader["doctor_nombre"].ToString(),
                                Doctor_especialidad = reader["doctor_especialidad"].ToString()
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

        // Obtiene las citas de un paciente específico
        // Para que los pacientes vean solo sus propias citas
        public List<Cita> GetCitasPorPaciente(int pacienteId)
        {
            var lista = new List<Cita>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_citas_por_paciente", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_paciente_id", pacienteId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Cita
                            {
                                Cita_id = Convert.ToInt32(reader["cita_id"]),
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                Motivo = reader["motivo"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Duracion_minutos = Convert.ToInt32(reader["duracion_minutos"]),
                                Paciente_nombre = reader["paciente_nombre"].ToString(),
                                Doctor_nombre = reader["doctor_nombre"].ToString(),
                                Doctor_especialidad = reader["doctor_especialidad"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetCitasPorPaciente: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Obtiene una cita específica por su ID
        // Retorna null si la cita no existe
        public Cita? GetById(int id)
        {
            Cita? cita = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_cita_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            cita = new Cita
                            {
                                Cita_id = Convert.ToInt32(reader["cita_id"]),
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                Motivo = reader["motivo"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Duracion_minutos = Convert.ToInt32(reader["duracion_minutos"]),
                                Paciente_nombre = reader["paciente_nombre"].ToString(),
                                Doctor_nombre = reader["doctor_nombre"].ToString(),
                                Doctor_especialidad = reader["doctor_especialidad"].ToString()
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
            return cita;
        }

        // Crea una cita (sp_guardar_cita, migración 007). El procedimiento rechaza fechas pasadas y
        // traslapes del doctor o del paciente; idCita es el id nuevo (0 si no se creó).
        // IMPORTANTE: Registra automáticamente en la bitácora después de crear
        public ResultadoCita Guardar(Cita cita, out int idCita) => Guardar(cita, out idCita, out _);

        // motivoBloqueo: solo si el resultado es BloqueoDelDoctor o BloqueoDeLaClinica (migración 011).
        // Mostrarlo siempre con ResultadoCitaMensajes, que se lo oculta al paciente cuando corresponde
        public ResultadoCita Guardar(Cita cita, out int idCita, out string? motivoBloqueo)
        {
            idCita = 0;
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_guardar_cita", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@p_id_paciente", cita.Paciente_id);
                cmd.Parameters.AddWithValue("@p_id_doctor", cita.Doctor_id);
                cmd.Parameters.AddWithValue("@p_fecha_hora", cita.Fecha_hora);
                cmd.Parameters.AddWithValue("@p_motivo", cita.Motivo ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@p_estado", cita.Estado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@p_duracion_minutos", cita.DuracionEfectiva);

                SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output };
                SqlParameter pIdCita = new SqlParameter("@p_id_cita", SqlDbType.Int) { Direction = ParameterDirection.Output };
                SqlParameter pMensajeError = ErrorProcedimiento.CrearParametro();
                cmd.Parameters.Add(pRespuesta);
                cmd.Parameters.Add(pIdCita);
                cmd.Parameters.Add(pMensajeError);
                SqlParameter pMotivoBloqueo = new SqlParameter("@p_motivo_bloqueo", SqlDbType.NVarChar, 200) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(pMotivoBloqueo);

                conn.Open();
                cmd.ExecuteNonQuery();

                int respuesta = Convert.ToInt32(pRespuesta.Value);
                motivoBloqueo = pMotivoBloqueo.Value as string;
                if (respuesta == -1)
                    _logger.LogError("sp_guardar_cita devolvió -1: {MensajeError}", ErrorProcedimiento.Leer(pMensajeError));

                var resultado = respuesta switch
                {
                    1 => ResultadoCita.Ok,
                    0 => ResultadoCita.TraslapeDoctor,
                    -2 => ResultadoCita.PacienteODoctorNoDisponible,
                    -3 => ResultadoCita.FechaEnElPasado,
                    -4 => ResultadoCita.TraslapePaciente,
                    -5 => ResultadoCita.DuracionInvalida,
                    -10 => ResultadoCita.FueraDeHorario,
                    -11 => ResultadoCita.BloqueoDelDoctor,
                    -12 => ResultadoCita.BloqueoDeLaClinica,
                    _ => ResultadoCita.Error
                };

                if (resultado == ResultadoCita.Ok)
                {
                    idCita = Convert.ToInt32(pIdCita.Value);
                    string detalle = $"Insertó cita: ID={idCita}, Paciente={cita.Paciente_id}, Doctor={cita.Doctor_id}, Fecha={cita.Fecha_hora:dd/MM/yyyy HH:mm}, Duración={cita.DuracionEfectiva} min";
                    RegistrarBitacora("INSERT", "Citas", idCita, detalle);
                }
                return resultado;
            }
        }

        // Compatibilidad con CitasController (antiguo): id de la cita nueva o 0
        public int Insert(Cita cita) => Guardar(cita, out var idCita) == ResultadoCita.Ok ? idCita : 0;

        // Actualiza una cita (sp_actualizar_cita, migración 007). Una cita vieja se puede editar,
        // pero no moverla a una fecha pasada; Duracion_minutos null conserva la duración actual.
        // También registra la actualización en la bitácora automáticamente
        public ResultadoCita Actualizar(Cita cita) => Actualizar(cita, out _);

        public ResultadoCita Actualizar(Cita cita, out string? motivoBloqueo)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_actualizar_cita", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@p_cita_id", cita.Cita_id);
                cmd.Parameters.AddWithValue("@p_id_paciente", cita.Paciente_id);
                cmd.Parameters.AddWithValue("@p_id_doctor", cita.Doctor_id);
                cmd.Parameters.AddWithValue("@p_fecha_hora", cita.Fecha_hora);
                cmd.Parameters.AddWithValue("@p_motivo", cita.Motivo ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@p_estado", cita.Estado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@p_duracion_minutos", cita.Duracion_minutos ?? (object)DBNull.Value);

                SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output };
                SqlParameter pMensajeError = ErrorProcedimiento.CrearParametro();
                cmd.Parameters.Add(pRespuesta);
                cmd.Parameters.Add(pMensajeError);
                SqlParameter pMotivoBloqueo = new SqlParameter("@p_motivo_bloqueo", SqlDbType.NVarChar, 200) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(pMotivoBloqueo);

                conn.Open();
                cmd.ExecuteNonQuery();

                int respuesta = Convert.ToInt32(pRespuesta.Value);
                motivoBloqueo = pMotivoBloqueo.Value as string;
                if (respuesta == -1)
                    _logger.LogError("sp_actualizar_cita devolvió -1 para la cita {Id}: {MensajeError}",
                        cita.Cita_id, ErrorProcedimiento.Leer(pMensajeError));

                var resultado = respuesta switch
                {
                    1 => ResultadoCita.Ok,
                    0 => ResultadoCita.TraslapeDoctor,
                    -2 => ResultadoCita.NoEncontrada,
                    -3 => ResultadoCita.PacienteODoctorNoDisponible,
                    -4 => ResultadoCita.TraslapePaciente,
                    -5 => ResultadoCita.FechaEnElPasado,
                    -6 => ResultadoCita.DuracionInvalida,
                    -10 => ResultadoCita.FueraDeHorario,
                    -11 => ResultadoCita.BloqueoDelDoctor,
                    -12 => ResultadoCita.BloqueoDeLaClinica,
                    _ => ResultadoCita.Error
                };

                if (resultado == ResultadoCita.Ok)
                {
                    string detalle = $"Actualizó cita: ID={cita.Cita_id}, Paciente={cita.Paciente_id}, Doctor={cita.Doctor_id}, Fecha={cita.Fecha_hora:dd/MM/yyyy HH:mm}";
                    RegistrarBitacora("UPDATE", "Citas", cita.Cita_id, detalle);
                }
                return resultado;
            }
        }

        // Compatibilidad con CitasController (antiguo)
        public bool Update(Cita cita) => Actualizar(cita) == ResultadoCita.Ok;

        // Cambia el estado de una cita (programada, completada, cancelada). Reactivar una cita
        // cancelada o completada se rechaza si su horario ya está ocupado.
        public ResultadoCita CambiarEstadoCita(int citaId, string estado) => CambiarEstadoCita(citaId, estado, out _);

        public ResultadoCita CambiarEstadoCita(int citaId, string estado, out string? motivoBloqueo)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_cambiar_estado_cita", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@p_cita_id", citaId);
                cmd.Parameters.AddWithValue("@p_estado", estado);

                SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output };
                SqlParameter pMensajeError = ErrorProcedimiento.CrearParametro();
                cmd.Parameters.Add(pRespuesta);
                cmd.Parameters.Add(pMensajeError);
                SqlParameter pMotivoBloqueo = new SqlParameter("@p_motivo_bloqueo", SqlDbType.NVarChar, 200) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(pMotivoBloqueo);

                conn.Open();
                cmd.ExecuteNonQuery();

                int respuesta = Convert.ToInt32(pRespuesta.Value);
                motivoBloqueo = pMotivoBloqueo.Value as string;
                if (respuesta == -1)
                    _logger.LogError("sp_cambiar_estado_cita devolvió -1 para la cita {Id}: {MensajeError}",
                        citaId, ErrorProcedimiento.Leer(pMensajeError));

                var resultado = respuesta switch
                {
                    1 => ResultadoCita.Ok,
                    0 => ResultadoCita.TraslapeDoctor,
                    -2 => ResultadoCita.NoEncontrada,
                    -4 => ResultadoCita.TraslapePaciente,
                    -10 => ResultadoCita.FueraDeHorario,
                    -11 => ResultadoCita.BloqueoDelDoctor,
                    -12 => ResultadoCita.BloqueoDeLaClinica,
                    _ => ResultadoCita.Error
                };

                if (resultado == ResultadoCita.Ok)
                {
                    string detalle = $"Cambió estado cita: ID={citaId}, Estado={estado}";
                    RegistrarBitacora("UPDATE", "Citas", citaId, detalle);
                }
                return resultado;
            }
        }

        public bool CambiarEstado(int citaId, string estado) => CambiarEstadoCita(citaId, estado) == ResultadoCita.Ok;

        // Verifica si un doctor está disponible en una fecha y hora específica
        // Previene conflictos de horario al crear o editar citas
        // Solo informativo: sp_guardar_cita / sp_actualizar_cita vuelven a validar dentro de su transacción
        public bool VerificarDisponibilidadDoctor(int doctorId, DateTime fechaHora, int? citaId = null, int? duracionMinutos = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_verificar_disponibilidad_doctor", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_id_doctor", doctorId);
                    cmd.Parameters.AddWithValue("@p_fecha_hora", fechaHora);
                    cmd.Parameters.AddWithValue("@p_cita_id", citaId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_duracion_minutos", duracionMinutos ?? (object)DBNull.Value);

                    SqlParameter pDisponible = new SqlParameter("@p_disponible", SqlDbType.Bit)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(pDisponible);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    return Convert.ToBoolean(pDisponible.Value);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en VerificarDisponibilidadDoctor: {ex.Message}");
                throw;
            }
        }

        // Obtiene lista de pacientes activos para dropdowns
        // Para formularios de creación y edición de citas
        public List<dynamic> GetPacientesActivos()
        {
            var pacientes = new List<dynamic>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_pacientes_activos", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            pacientes.Add(new
                            {
                                paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                nombre = reader["nombre"].ToString(),
                                email = reader["email"].ToString(),
                                telefono = reader["telefono"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetPacientesActivos: {ex.Message}");
            }
            return pacientes;
        }

        // Obtiene lista de doctores activos para dropdowns
        // Para formularios de creación y edición de citas
        public List<dynamic> GetDoctoresActivos()
        {
            var doctores = new List<dynamic>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_doctores_activos", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            doctores.Add(new
                            {
                                doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                nombre = reader["nombre"].ToString(),
                                email = reader["email"].ToString(),
                                telefono = reader["telefono"].ToString(),
                                especialidad = reader["especialidad"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetDoctoresActivos: {ex.Message}");
            }
            return doctores;
        }

        // Proporciona lista de estados válidos para citas
        // Para validación y controles de interfaz de usuario
        public List<string> GetEstadosCita()
        {
            return new List<string> { "programada", "completada", "cancelada" };
        }

        // Obtiene citas dentro de un rango de fechas específico
        // Para reportes y análisis de actividad por período
        public List<Cita> GetCitasPorRangoFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            var lista = new List<Cita>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_citas_por_rango_fechas", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_fecha_inicio", fechaInicio.Date);
                    cmd.Parameters.AddWithValue("@p_fecha_fin", fechaFin.Date);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Cita
                            {
                                Cita_id = Convert.ToInt32(reader["cita_id"]),
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                Motivo = reader["motivo"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Duracion_minutos = Convert.ToInt32(reader["duracion_minutos"]),
                                Paciente_nombre = reader["paciente_nombre"].ToString(),
                                Doctor_nombre = reader["doctor_nombre"].ToString(),
                                Doctor_especialidad = reader["doctor_especialidad"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetCitasPorRangoFechas: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Obtiene todas las citas asignadas a un doctor específico
        // Para que los doctores vean su propia agenda
        public List<Cita> GetCitasPorDoctor(int doctorId)
        {
            var lista = new List<Cita>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_citas_por_doctor", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_doctor_id", doctorId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Cita
                            {
                                Cita_id = Convert.ToInt32(reader["cita_id"]),
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                Motivo = reader["motivo"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Duracion_minutos = Convert.ToInt32(reader["duracion_minutos"]),
                                Paciente_nombre = reader["paciente_nombre"].ToString(),
                                Doctor_nombre = reader["doctor_nombre"].ToString(),
                                Doctor_especialidad = reader["doctor_especialidad"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetCitasPorDoctor: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Obtiene citas filtradas por estado específico
        // Para reportes y análisis de estados de citas
        public List<Cita> GetCitasPorEstado(string estado)
        {
            var lista = new List<Cita>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_citas_por_estado", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_estado", estado);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Cita
                            {
                                Cita_id = Convert.ToInt32(reader["cita_id"]),
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Fecha_hora = Convert.ToDateTime(reader["fecha_hora"]),
                                Motivo = reader["motivo"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Duracion_minutos = Convert.ToInt32(reader["duracion_minutos"]),
                                Paciente_nombre = reader["paciente_nombre"].ToString(),
                                Doctor_nombre = reader["doctor_nombre"].ToString(),
                                Doctor_especialidad = reader["doctor_especialidad"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetCitasPorEstado: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Registra automáticamente operaciones en la bitácora del sistema
        // Proporciona trazabilidad completa de todas las operaciones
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