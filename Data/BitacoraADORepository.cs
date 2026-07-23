using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    // Repositorio para el sistema de bitácora - Creado por Carlos Rodriguez
    //   Gestión completa de auditoría y trazabilidad del sistema
    //  Registro de todos los movimientos y operaciones
    // 
    public class BitacoraADORepository
    {
        private readonly string _connectionString;

        // Inicializamos la conexión a la base de datos
        // Obtenemos la cadena de conexión desde la configuración
        public BitacoraADORepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        // Obtiene todos los registros de la bitácora del sistema
        // Lista completa ordenada cronológicamente para revisión general
        public List<Bitacora> GetAll()
        {
            var lista = new List<Bitacora>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_bitacora_completa", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Bitacora
                            {
                                IdBitacora = Convert.ToInt32(reader["id_bitacora"]),
                                FechaMovimiento = Convert.ToDateTime(reader["fecha_movimiento"]),
                                TipoOperacion = reader["tipoOperacion"]?.ToString() ?? "",
                                NombreTabla = reader["nombre_tabla"]?.ToString() ?? "",
                                IdRegistroAfectado = Convert.ToInt32(reader["id_registro_afectado"]),
                                Detalle = reader["detalle"]?.ToString() ?? ""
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

        // Obtiene registros de bitácora filtrados por rango de fechas
        // Útil para auditorías específicas de períodos de tiempo
        public List<Bitacora> GetByRangoFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            var lista = new List<Bitacora>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_bitacora_por_fechas", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@fecha_inicio", fechaInicio.Date);
                    cmd.Parameters.AddWithValue("@fecha_fin", fechaFin.Date);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Bitacora
                            {
                                IdBitacora = Convert.ToInt32(reader["id_bitacora"]),
                                FechaMovimiento = Convert.ToDateTime(reader["fecha_movimiento"]),
                                TipoOperacion = reader["tipoOperacion"]?.ToString() ?? "",
                                NombreTabla = reader["nombre_tabla"]?.ToString() ?? "",
                                IdRegistroAfectado = Convert.ToInt32(reader["id_registro_afectado"]),
                                Detalle = reader["detalle"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetByRangoFechas: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Obtiene registros de bitácora filtrados por tipo de operación
        // Como INSERT, UPDATE, DELETE para analizar patrones específicos
        public List<Bitacora> GetByTipoOperacion(string tipoOperacion)
        {
            var lista = new List<Bitacora>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_bitacora_por_operacion", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@tipo_operacion", tipoOperacion);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Bitacora
                            {
                                IdBitacora = Convert.ToInt32(reader["id_bitacora"]),
                                FechaMovimiento = Convert.ToDateTime(reader["fecha_movimiento"]),
                                TipoOperacion = reader["tipoOperacion"]?.ToString() ?? "",
                                NombreTabla = reader["nombre_tabla"]?.ToString() ?? "",
                                IdRegistroAfectado = Convert.ToInt32(reader["id_registro_afectado"]),
                                Detalle = reader["detalle"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetByTipoOperacion: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Obtiene registros de bitácora filtrados por nombre de tabla
        // Para auditoría específica de cambios en una tabla particular
        public List<Bitacora> GetByNombreTabla(string nombreTabla)
        {
            var lista = new List<Bitacora>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_bitacora_por_tabla", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@nombre_tabla", nombreTabla);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Bitacora
                            {
                                IdBitacora = Convert.ToInt32(reader["id_bitacora"]),
                                FechaMovimiento = Convert.ToDateTime(reader["fecha_movimiento"]),
                                TipoOperacion = reader["tipoOperacion"]?.ToString() ?? "",
                                NombreTabla = reader["nombre_tabla"]?.ToString() ?? "",
                                IdRegistroAfectado = Convert.ToInt32(reader["id_registro_afectado"]),
                                Detalle = reader["detalle"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetByNombreTabla: {ex.Message}");
                throw;
            }
            return lista;
        }

        // Obtiene lista de tipos de operación únicos para controles de filtro
        // Agregar más tipos de operación según evolucione el sistema
        public List<string> GetTiposOperacion()
        {
            var tipos = new List<string>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT DISTINCT tipoOperacion FROM BitacoraMovimientos ORDER BY tipoOperacion", conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tipos.Add(reader["tipoOperacion"]?.ToString() ?? "");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetTiposOperacion: {ex.Message}");
            }
            return tipos;
        }

        // Obtiene lista de nombres de tabla únicos para controles de filtro
        // Útil para poblar dropdowns en la interfaz de filtrado
        public List<string> GetNombresTabla()
        {
            var tablas = new List<string>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT DISTINCT nombre_tabla FROM BitacoraMovimientos ORDER BY nombre_tabla", conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tablas.Add(reader["nombre_tabla"]?.ToString() ?? "");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetNombresTabla: {ex.Message}");
            }
            return tablas;
        }
    }
}