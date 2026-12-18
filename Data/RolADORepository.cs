using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: RolADORepository
        DESCRIPCIÓN: Maneja todas las operaciones relacionadas con la gestión de roles del sistema
        FUNCIONALIDADES: CRUD de roles y asignación de permisos
        ALCANCE: Proporciona servicios completos para el sistema de administración de roles
    */
    public class RolADORepository
    {
        // Cadena de conexión a la base de datos
        private readonly string _connectionString;

        /*
            CONSTRUCTOR: Inicializa la conexión a la base de datos
            CONFIGURACIÓN: Obtiene connection string desde appsettings.json
        */
        public RolADORepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        /*
            MÉTODO: GetAll
            DESCRIPCIÓN: Obtiene todos los roles del sistema
            FUNCIONALIDAD: Lista completa de roles disponibles
            USO: Para vistas de administración que requieren listado completo de roles
        */
        public List<Rol> GetAll()
        {
            var lista = new List<Rol>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_rol", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Rol
                            {
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString()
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
            DESCRIPCIÓN: Obtiene un rol específico por su ID
            VALIDACIÓN: Retorna null si el rol no existe
            USO: Para visualizar y editar información detallada de un rol
        */
        public Rol? GetById(int id)
        {
            Rol? rol = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_rol_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            rol = new Rol
                            {
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString()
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
            return rol;
        }

        /*
            MÉTODO: Insert
            DESCRIPCIÓN: Crea un nuevo rol en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de crear
            VALIDACIÓN: Usa stored procedure con parámetro de salida para confirmación
        */
        public int Insert(Rol rol)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_guardar_rol", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_nombre", rol.Nombre);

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
                        using (SqlCommand cmdId = new SqlCommand("SELECT MAX(id_rol) FROM Roles", conn))
                        {
                            var result = cmdId.ExecuteScalar();
                            newId = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                        }
                    }

                    if (respuesta == 1 && newId > 0)
                    {
                        string detalle = $"Insertó rol: ID={newId}, Nombre={rol.Nombre}";
                        RegistrarBitacora("INSERT", "Roles", newId, detalle);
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
            DESCRIPCIÓN: Actualiza un rol existente en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de actualizar
            FUNCIONALIDAD: Permite modificar el nombre del rol
        */
        public bool Update(Rol rol)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_actualizar_rol", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_rol_id", rol.Rol_id);
                    cmd.Parameters.AddWithValue("@p_nombre", rol.Nombre);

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
                        string detalle = $"Actualizó rol: ID={rol.Rol_id}, Nombre={rol.Nombre}";
                        RegistrarBitacora("UPDATE", "Roles", rol.Rol_id, detalle);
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