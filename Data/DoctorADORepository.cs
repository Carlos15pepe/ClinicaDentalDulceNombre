using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: DoctorADORepository
        DESCRIPCIÓN: Maneja todas las operaciones relacionadas con la gestión de doctores
        FUNCIONALIDADES: CRUD de doctores, asignación de roles y gestión de estado activo/inactivo
        ALCANCE: Proporciona servicios completos para el sistema de administración de doctores
    */
    public class DoctorADORepository
    {
        // Cadena de conexión a la base de datos
        private readonly string _connectionString;

        /*
            CONSTRUCTOR: Inicializa la conexión a la base de datos
            CONFIGURACIÓN: Obtiene connection string desde appsettings.json
        */
        public DoctorADORepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        /*
            MÉTODO: GetAll
            DESCRIPCIÓN: Obtiene todos los doctores del sistema con información relacionada
            FUNCIONALIDAD: Incluye información del rol asignado y estado activo/inactivo
            USO: Para vistas de administración que requieren listado completo de doctores
        */
        public List<Doctor> GetAll()
        {
            var lista = new List<Doctor>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_doctores", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Doctor
                            {
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString(),
                                Email = reader["email"].ToString(),
                                Telefono = reader["telefono"].ToString(),
                                Especialidad = reader["especialidad"].ToString(),
                                Activo = Convert.ToBoolean(reader["activo"]),
                                Rol_nombre = reader["rol_nombre"].ToString()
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
            DESCRIPCIÓN: Obtiene un doctor específico por su ID
            VALIDACIÓN: Retorna null si el doctor no existe
            USO: Para visualizar y editar información detallada de un doctor
        */
        public Doctor? GetById(int id)
        {
            Doctor? doctor = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_doctor_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            doctor = new Doctor
                            {
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString(),
                                Email = reader["email"].ToString(),
                                Telefono = reader["telefono"].ToString(),
                                Especialidad = reader["especialidad"].ToString(),
                                Activo = Convert.ToBoolean(reader["activo"]),
                                Rol_nombre = reader["rol_nombre"].ToString()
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
            return doctor;
        }

        /*
            MÉTODO: Insert
            DESCRIPCIÓN: Crea un nuevo doctor en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de crear
            VALIDACIÓN: Usa stored procedure con parámetro de salida para confirmación
        */
        public int Insert(Doctor doctor)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_guardar_doctor", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_id_rol", doctor.Rol_id);
                    cmd.Parameters.AddWithValue("@p_nombre", doctor.Nombre);
                    cmd.Parameters.AddWithValue("@p_email", doctor.Email);
                    cmd.Parameters.AddWithValue("@p_telefono", doctor.Telefono ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_especialidad", doctor.Especialidad ?? (object)DBNull.Value);

                    SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(pRespuesta);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    int respuesta = Convert.ToInt32(pRespuesta.Value);
                    int newId = 0;

                    if (respuesta == 1)
                    {
                        using (SqlCommand cmdId = new SqlCommand("SELECT MAX(id_doctor) FROM Doctores", conn))
                        {
                            var result = cmdId.ExecuteScalar();
                            newId = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                        }
                    }

                    if (respuesta == 1 && newId > 0)
                    {
                        string detalle = $"Insertó doctor: ID={newId}, Nombre={doctor.Nombre}";
                        RegistrarBitacora("INSERT", "Doctores", newId, detalle);
                    }

                    return newId;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en Insert: {ex.Message}");
                throw;
            }
        }

        /*
            MÉTODO: Update
            DESCRIPCIÓN: Actualiza un doctor existente en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de actualizar
            FUNCIONALIDAD: Permite cambiar datos personales y estado activo/inactivo
        */
        public bool Update(Doctor doctor)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_actualizar_doctor", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_doctor_id", doctor.Doctor_id);
                    cmd.Parameters.AddWithValue("@p_id_rol", doctor.Rol_id);
                    cmd.Parameters.AddWithValue("@p_nombre", doctor.Nombre);
                    cmd.Parameters.AddWithValue("@p_email", doctor.Email);
                    cmd.Parameters.AddWithValue("@p_telefono", doctor.Telefono ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_especialidad", doctor.Especialidad ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@p_activo", doctor.Activo);

                    SqlParameter pRespuesta = new SqlParameter("@p_respuesta", SqlDbType.Int)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(pRespuesta);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    int respuesta = Convert.ToInt32(pRespuesta.Value);

                    if (respuesta == 1)
                    {
                        string detalle = $"Actualizó doctor: ID={doctor.Doctor_id}, Nombre={doctor.Nombre}";
                        RegistrarBitacora("UPDATE", "Doctores", doctor.Doctor_id, detalle);
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en Update: {ex.Message}");
                throw;
            }
        }

        /*
            MÉTODO: GetRolDoctorId
            DESCRIPCIÓN: Obtiene el ID del rol "Doctor" automáticamente
            USO: Para asignar automáticamente el rol Doctor sin mostrar dropdown
        */
        public int GetRolDoctorId()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT id_rol FROM Roles WHERE nombre_rol = 'Doctor'", conn))
                {
                    conn.Open();
                    var result = cmd.ExecuteScalar();
                    return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetRolDoctorId: {ex.Message}");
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