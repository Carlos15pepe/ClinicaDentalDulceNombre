using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Data
{
    // Repositorio para el sistema de ayuda - Creado por Carlos Rodriguez
    //   Gestión completa de FAQs y soporte al usuario
    //  Sistema de contacto y búsqueda de información
    // 
    public class AyudaADORepository
    {
        private readonly string _connectionString;
        private readonly ILogger<AyudaADORepository> _logger;

        // Inicializamos la conexión a la base de datos
        // Obtenemos la cadena de conexión desde la configuración
        public AyudaADORepository(IConfiguration configuration, ILogger<AyudaADORepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // Obtiene todas las preguntas frecuentes activas del sistema
        // Solo muestra las FAQs que están marcadas como activas
        public List<AyudaFAQ> GetFAQActivas()
        {
            var lista = new List<AyudaFAQ>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_faq_activas", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new AyudaFAQ
                            {
                                IdFAQ = Convert.ToInt32(reader["id_faq"]),
                                Pregunta = reader["pregunta"]?.ToString() ?? "",
                                Respuesta = reader["respuesta"]?.ToString() ?? "",
                                Categoria = reader["categoria"]?.ToString() ?? "",
                                Orden = Convert.ToInt32(reader["orden"]),
                                EsActivo = Convert.ToBoolean(reader["es_activo"]),
                                FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"]),
                                CategoriaDisplay = ObtenerDisplayCategoria(reader["categoria"]?.ToString() ?? "")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetFAQActivas: {ex.Message}");
            }
            return lista;
        }

        // Obtiene FAQs filtradas por una categoría específica
        // Útil para mostrar preguntas de un módulo particular del sistema
        public List<AyudaFAQ> GetFAQsPorCategoria(string categoria)
        {
            var lista = new List<AyudaFAQ>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_faq_por_categoria", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@categoria", categoria);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new AyudaFAQ
                            {
                                IdFAQ = Convert.ToInt32(reader["id_faq"]),
                                Pregunta = reader["pregunta"]?.ToString() ?? "",
                                Respuesta = reader["respuesta"]?.ToString() ?? "",
                                Categoria = reader["categoria"]?.ToString() ?? "",
                                Orden = Convert.ToInt32(reader["orden"]),
                                EsActivo = Convert.ToBoolean(reader["es_activo"]),
                                FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"]),
                                CategoriaDisplay = ObtenerDisplayCategoria(reader["categoria"]?.ToString() ?? "")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetFAQsPorCategoria: {ex.Message}");
            }
            return lista;
        }

        // Busca texto en las preguntas y respuestas de las FAQs
        // Encuentra coincidencias parciales para ayudar a los usuarios a encontrar información
        public List<AyudaFAQ> BuscarEnFAQs(string terminoBusqueda)
        {
            var lista = new List<AyudaFAQ>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_buscar_en_faq", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@termino_busqueda", terminoBusqueda);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new AyudaFAQ
                            {
                                IdFAQ = Convert.ToInt32(reader["id_faq"]),
                                Pregunta = reader["pregunta"]?.ToString() ?? "",
                                Respuesta = reader["respuesta"]?.ToString() ?? "",
                                Categoria = reader["categoria"]?.ToString() ?? "",
                                Orden = Convert.ToInt32(reader["orden"]),
                                EsActivo = Convert.ToBoolean(reader["es_activo"]),
                                FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"]),
                                CategoriaDisplay = ObtenerDisplayCategoria(reader["categoria"]?.ToString() ?? "")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en BuscarEnFAQs: {ex.Message}");
            }
            return lista;
        }

        // Guarda las solicitudes de contacto de soporte en la base de datos
        // Incluye manejo de prioridades para atender las solicitudes más urgentes primero
        public bool GuardarContactoSoporte(ContactoSoporte contacto)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_guardar_contacto_soporte", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@nombre", contacto.Nombre);
                    cmd.Parameters.AddWithValue("@email", contacto.Email);
                    cmd.Parameters.AddWithValue("@asunto", contacto.Asunto);
                    cmd.Parameters.AddWithValue("@mensaje", contacto.Mensaje);
                    cmd.Parameters.AddWithValue("@modulo_sistema", contacto.ModuloSistema ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@prioridad", contacto.Prioridad);

                    SqlParameter pRespuesta = new SqlParameter("@respuesta", SqlDbType.Int)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(pRespuesta);
                    SqlParameter pMensajeError = ErrorProcedimiento.CrearParametro();
                    cmd.Parameters.Add(pMensajeError);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    int respuesta = Convert.ToInt32(pRespuesta.Value);
                    if (respuesta != 1)
                        _logger.LogError("sp_guardar_contacto_soporte devolvió {Respuesta}: {MensajeError}",
                            respuesta, ErrorProcedimiento.Leer(pMensajeError));
                    return respuesta == 1;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GuardarContactoSoporte: {ex.Message}");
                return false;
            }
        }

        // Define las categorías disponibles para organizar las FAQs
      
        public List<AyudaCategoria> GetCategoriasFAQ()
        {
            return new List<AyudaCategoria>
            {
                new AyudaCategoria { Valor = "general", Texto = "General" },
                new AyudaCategoria { Valor = "pacientes", Texto = "Gestión de Pacientes" },
                new AyudaCategoria { Valor = "doctores", Texto = "Gestión de Doctores" },
                new AyudaCategoria { Valor = "citas", Texto = "Gestión de Citas" },
                new AyudaCategoria { Valor = "diagnosticos", Texto = "Diagnósticos" },
                new AyudaCategoria { Valor = "tratamientos", Texto = "Tratamientos" },
                new AyudaCategoria { Valor = "reportes", Texto = "Reportes y Estadísticas" },
                new AyudaCategoria { Valor = "bitacora", Texto = "Bitácora del Sistema" }
            };
        }

        // Proporciona la lista de módulos del sistema para el formulario de contacto
        // Ayuda a los usuarios a especificar en qué parte del sistema necesitan ayuda
        public List<string> GetModulosSistema()
        {
            return new List<string>
            {
                "Pacientes",
                "Doctores",
                "Citas",
                "Diagnósticos",
                "Tratamientos",
                "Reportes",
                "Bitácora",
                "General del Sistema"
            };
        }

        // Convierte el valor interno de categoría a texto legible para mostrar
        // Por ejemplo, convierte "pacientes" a "Gestión de Pacientes"
        private string ObtenerDisplayCategoria(string categoria)
        {
            var categorias = GetCategoriasFAQ();
            var cat = categorias.FirstOrDefault(c => c.Valor == categoria);
            return cat?.Texto ?? categoria;
        }
    }
}