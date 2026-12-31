using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: TratamientoADORepository
        DESCRIPCIÓN: Maneja todas las operaciones relacionadas con la gestión de tratamientos dentales
        FUNCIONALIDADES: CRUD de tratamientos y asociación con diagnósticos
        ALCANCE: Proporciona servicios completos para el catálogo de tratamientos del sistema
    */
    public class TratamientoADORepository
    {
        // Cadena de conexión a la base de datos
        private readonly string _connectionString;

        /*
            CONSTRUCTOR: Inicializa la conexión a la base de datos
            CONFIGURACIÓN: Obtiene connection string desde appsettings.json
        */
        public TratamientoADORepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        /*
            MÉTODO: GetAll
            DESCRIPCIÓN: Obtiene todos los tratamientos del sistema
            FUNCIONALIDAD: Lista completa de tratamientos dentales disponibles
            USO: Para catálogos y selección de tratamientos en diagnósticos
        */
        public List<Tratamiento> GetAll()
        {
            var lista = new List<Tratamiento>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_tratamientos", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Tratamiento
                            {
                                Tratamiento_id = Convert.ToInt32(reader["tratamiento_id"]),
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
            DESCRIPCIÓN: Obtiene un tratamiento específico por su ID
            VALIDACIÓN: Retorna null si el tratamiento no existe
            USO: Para visualizar y editar información detallada de un tratamiento
        */
        public Tratamiento? GetById(int id)
        {
            Tratamiento? tratamiento = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_tratamiento_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Id", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            tratamiento = new Tratamiento
                            {
                                Tratamiento_id = Convert.ToInt32(reader["tratamiento_id"]),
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
            return tratamiento;
        }

        /*
            MÉTODO: Insert
            DESCRIPCIÓN: Crea un nuevo tratamiento en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de crear
            VALIDACIÓN: Usa stored procedure con parámetro de salida para confirmación
        */
        public int Insert(Tratamiento tratamiento)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_guardar_tratamiento", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_nombre", tratamiento.Nombre);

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
                        using (SqlCommand cmdId = new SqlCommand("SELECT MAX(id_tratamiento) FROM Tratamientos", conn))
                        {
                            var result = cmdId.ExecuteScalar();
                            newId = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                        }
                    }

                    if (respuesta == 1 && newId > 0)
                    {
                        string detalle = $"Insertó tratamiento: ID={newId}, Nombre={tratamiento.Nombre}";
                        RegistrarBitacora("INSERT", "Tratamientos", newId, detalle);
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
            DESCRIPCIÓN: Actualiza un tratamiento existente en el sistema
            AUDITORÍA: Registra automáticamente en bitácora después de actualizar
            FUNCIONALIDAD: Permite modificar el nombre del tratamiento
        */
        public bool Update(Tratamiento tratamiento)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_actualizar_tratamiento", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@p_tratamiento_id", tratamiento.Tratamiento_id);
                    cmd.Parameters.AddWithValue("@p_nombre", tratamiento.Nombre);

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
                        string detalle = $"Actualizó tratamiento: ID={tratamiento.Tratamiento_id}, Nombre={tratamiento.Nombre}";
                        RegistrarBitacora("UPDATE", "Tratamientos", tratamiento.Tratamiento_id, detalle);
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
