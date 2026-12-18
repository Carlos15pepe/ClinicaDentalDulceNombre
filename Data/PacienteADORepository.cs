using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace ClinicaDentalDulceNombre.Data
{
    // Códigos de respuesta de sp_guardar_paciente / sp_actualizar_paciente
    public enum ResultadoPaciente
    {
        Exito = 1,
        EmailDuplicado = 0,
        Error = -1,
        NoEncontrado = -2,
        CedulaDuplicada = -3
    }

    /*
        REPOSITORIO: PacienteADORepository
        DESCRIPCIÓN: Maneja todas las operaciones relacionadas con la gestión de pacientes
        FUNCIONALIDADES: CRUD de pacientes, asignación de roles y gestión de estado activo/inactivo
        ALCANCE: Proporciona servicios completos para el sistema de administración de pacientes
    */
    public class PacienteADORepository
    {
        // Cadena de conexión a la base de datos
        private readonly string _connectionString;

        // Log del servidor: errores de BD y detalle de @p_mensaje_error de los procedimientos
        private readonly ILogger<PacienteADORepository> _logger;

        /*
            CONSTRUCTOR: Inicializa la conexión a la base de datos
            CONFIGURACIÓN: Obtiene connection string desde appsettings.json
        */
        public PacienteADORepository(IConfiguration configuration, ILogger<PacienteADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        /*
            MÉTODO: GetAll
            DESCRIPCIÓN: Obtiene todos los pacientes del sistema con información relacionada
            FUNCIONALIDAD: Incluye información del rol asignado, datos personales y estado activo/inactivo
            USO: Para vistas de administración que requieren listado completo de pacientes
        */
        public List<Paciente> GetAll()
        {
            var lista = new List<Paciente>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_pacientes", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Paciente
                            {
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString(),
                                Email = reader["email"].ToString(),
                                Telefono = reader["telefono"].ToString(),
                                Fecha_nacimiento = reader["fecha_nacimiento"] != DBNull.Value ? Convert.ToDateTime(reader["fecha_nacimiento"]) : null,
                                Direccion = reader["direccion"].ToString(),
                                Activo = Convert.ToBoolean(reader["activo"]),
                                Cedula = reader["cedula"] as string,
                                Rol_nombre = reader["rol_nombre"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en sp_listar_pacientes");
                throw;
            }
            return lista;
        }

        /*
            MÉTODO: GetById
            DESCRIPCIÓN: Obtiene un paciente específico por su ID
            VALIDACIÓN: Retorna null si el paciente no existe
            USO: Para visualizar y editar información detallada de un paciente
        */
        public Paciente? GetById(int id)
        {
            Paciente? paciente = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_paciente_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            paciente = new Paciente
                            {
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString(),
                                Email = reader["email"].ToString(),
                                Telefono = reader["telefono"].ToString(),
                                Fecha_nacimiento = reader["fecha_nacimiento"] != DBNull.Value ? Convert.ToDateTime(reader["fecha_nacimiento"]) : null,
                                Direccion = reader["direccion"].ToString(),
                                Activo = Convert.ToBoolean(reader["activo"]),
                                Cedula = reader["cedula"] as string,
                                Rol_nombre = reader["rol_nombre"].ToString()
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en sp_obtener_paciente_por_id para el paciente {Id}", id);
                throw;
            }
            return paciente;
        }

        /*
            MÉTODO: Insert
            DESCRIPCIÓN: Crea un nuevo paciente en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de crear
            VALIDACIÓN: Usa stored procedure con parámetro de salida para confirmación
            RETORNO: Código del SP (éxito, email duplicado, cédula duplicada o error)
        */
        public ResultadoPaciente Insert(Paciente paciente)
        {
            try
            {
                // La cédula se guarda solo con dígitos
                paciente.Cedula = CedulaHelper.Normalizar(paciente.Cedula);

                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_guardar_paciente", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_id_rol", paciente.Rol_id);
                    cmd.Parameters.AddWithValue("@p_nombre", paciente.Nombre);
                    cmd.Parameters.AddWithValue("@p_email", paciente.Email);
                    cmd.Parameters.AddWithValue("@p_telefono", paciente.Telefono ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_fecha_nacimiento", paciente.Fecha_nacimiento ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_direccion", paciente.Direccion ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_cedula", paciente.Cedula ?? (object)DBNull.Value);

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
                    if (respuesta == (int)ResultadoPaciente.Error)
                    {
                        _logger.LogError("sp_guardar_paciente devolvió -1: {MensajeError}",
                            ErrorProcedimiento.Leer(pMensajeError));
                    }
                    int newId = 0;

                    if (respuesta == 1)
                    {
                        using (SqlCommand cmdId = new SqlCommand("SELECT MAX(id_paciente) FROM Pacientes", conn))
                        {
                            var result = cmdId.ExecuteScalar();
                            newId = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                        }
                    }

                    if (respuesta == 1 && newId > 0)
                    {
                        string detalle = $"Insertó paciente: ID={newId}, Nombre={paciente.Nombre}, Cédula={paciente.Cedula ?? "N/A"}";
                        RegistrarBitacora("INSERT", "Pacientes", newId, detalle);
                    }

                    return (ResultadoPaciente)respuesta;
                }
            }
            catch
            {
                // PacienteADOController registra la excepción completa; aquí solo se propaga
                // (registrarla también aquí la duplicaría en el log)
                throw;
            }
        }

        /*
            MÉTODO: Update
            DESCRIPCIÓN: Actualiza un paciente existente en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de actualizar
            FUNCIONALIDAD: Permite cambiar rol, datos personales y estado activo/inactivo
            RETORNO: Código del SP (éxito, no encontrado, email o cédula duplicada, error)
        */
        public ResultadoPaciente Update(Paciente paciente)
        {
            try
            {
                paciente.Cedula = CedulaHelper.Normalizar(paciente.Cedula);

                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_actualizar_paciente", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_paciente_id", paciente.Paciente_id);
                    cmd.Parameters.AddWithValue("@p_id_rol", paciente.Rol_id);
                    cmd.Parameters.AddWithValue("@p_nombre", paciente.Nombre);
                    cmd.Parameters.AddWithValue("@p_email", paciente.Email);
                    cmd.Parameters.AddWithValue("@p_telefono", paciente.Telefono ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_fecha_nacimiento", paciente.Fecha_nacimiento ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_direccion", paciente.Direccion ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_activo", paciente.Activo);
                    cmd.Parameters.AddWithValue("@p_cedula", paciente.Cedula ?? (object)DBNull.Value);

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
                    if (respuesta == (int)ResultadoPaciente.Error)
                    {
                        _logger.LogError("sp_actualizar_paciente devolvió -1 para el paciente {Id}: {MensajeError}",
                            paciente.Paciente_id, ErrorProcedimiento.Leer(pMensajeError));
                    }

                    if (respuesta == 1)
                    {
                        string detalle = $"Actualizó paciente: ID={paciente.Paciente_id}, Nombre={paciente.Nombre}, Cédula={paciente.Cedula ?? "N/A"}";
                        RegistrarBitacora("UPDATE", "Pacientes", paciente.Paciente_id, detalle);
                    }
                    return (ResultadoPaciente)respuesta;
                }
            }
            catch
            {
                // PacienteADOController registra la excepción completa; aquí solo se propaga
                throw;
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
                _logger.LogError(ex, "Error al registrar en bitácora: {Operacion} {Tabla} {Id}", operacion, tabla, idRegistro);
            }
        }

        /*
            MÉTODO: GetRoles
            DESCRIPCIÓN: Obtiene lista de roles disponibles para asignar a pacientes
            USO: Para dropdowns en formularios de creación y edición de pacientes
        */
        public List<dynamic> GetRoles()
        {
            var roles = new List<dynamic>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT id_rol, nombre_rol FROM Roles ORDER BY nombre_rol", conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            roles.Add(new
                            {
                                id_rol = Convert.ToInt32(reader["id_rol"]),
                                nombre_rol = reader["nombre_rol"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los roles para pacientes");
            }
            return roles;
        }
    }
}