using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        REPOSITORIO: VersionADORepository
        DESCRIPCIÓN: Maneja todas las operaciones relacionadas con la gestión de versiones del sistema
        FUNCIONALIDADES: Control de versiones, información del sistema y estadísticas de versionado
        ALCANCE: Proporciona servicios completos para el sistema de control de versiones y información técnica
    */
    public class VersionADORepository
    {
        // Cadena de conexión a la base de datos
        private readonly string _connectionString;

        /*
            CONSTRUCTOR: Inicializa la conexión a la base de datos
            CONFIGURACIÓN: Obtiene connection string desde appsettings.json
        */
        public VersionADORepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        /*
            MÉTODO: GetVersionActual
            DESCRIPCIÓN: Obtiene la versión actual del sistema desde la base de datos
            RESILIENCIA: Incluye manejo de errores con versión por defecto en caso de fallo
            USO: Para mostrar información de versión en la interfaz y reportes
        */
        public VersionInfo GetVersionActual()
        {
            VersionInfo version = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_version_actual", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            version = new VersionInfo
                            {
                                IdVersion = Convert.ToInt32(reader["id_version"]),
                                NumeroVersion = reader["numero_version"]?.ToString() ?? "",
                                NombreVersion = reader["nombre_version"]?.ToString() ?? "",
                                FechaLanzamiento = Convert.ToDateTime(reader["fecha_lanzamiento"]),
                                TipoVersion = reader["tipo_version"]?.ToString() ?? "Estable",
                                Cambios = reader["cambios"]?.ToString() ?? "",
                                Caracteristicas = reader["caracteristicas"]?.ToString() ?? "",
                                Correcciones = reader["correcciones"]?.ToString() ?? "",
                                EsVersionActual = Convert.ToBoolean(reader["es_version_actual"]),
                                RequisitosSistema = reader["requisitos_sistema"]?.ToString() ?? "",
                                NotasInstalacion = reader["notas_instalacion"]?.ToString() ?? "",
                                FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"])
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetVersionActual: {ex.Message}");
                // En caso de error, retornar una versión por defecto
                version = new VersionInfo
                {
                    NumeroVersion = "1.0.0",
                    NombreVersion = "Lanzamiento Inicial",
                    FechaLanzamiento = new DateTime(2025, 10, 20),
                    TipoVersion = "Estable",
                    EsVersionActual = true
                };
            }
            return version;
        }

        /*
            MÉTODO: GetAllVersiones
            DESCRIPCIÓN: Obtiene todas las versiones registradas en el sistema
            RESILIENCIA: Incluye manejo de errores con datos por defecto en caso de fallo
            USO: Para mostrar historial completo de versiones y reportes de evolución
        */
        public List<VersionInfo> GetAllVersiones()
        {
            var lista = new List<VersionInfo>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_listar_todas_versiones", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new VersionInfo
                            {
                                IdVersion = Convert.ToInt32(reader["id_version"]),
                                NumeroVersion = reader["numero_version"]?.ToString() ?? "",
                                NombreVersion = reader["nombre_version"]?.ToString() ?? "",
                                FechaLanzamiento = Convert.ToDateTime(reader["fecha_lanzamiento"]),
                                TipoVersion = reader["tipo_version"]?.ToString() ?? "Estable",
                                Cambios = reader["cambios"]?.ToString() ?? "",
                                Caracteristicas = reader["caracteristicas"]?.ToString() ?? "",
                                Correcciones = reader["correcciones"]?.ToString() ?? "",
                                EsVersionActual = Convert.ToBoolean(reader["es_version_actual"]),
                                RequisitosSistema = reader["requisitos_sistema"]?.ToString() ?? "",
                                NotasInstalacion = reader["notas_instalacion"]?.ToString() ?? "",
                                FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"])
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetAllVersiones: {ex.Message}");
                // En caso de error, retornar lista con versión por defecto
                lista.Add(new VersionInfo
                {
                    IdVersion = 1,
                    NumeroVersion = "1.0.0",
                    NombreVersion = "Lanzamiento Inicial",
                    FechaLanzamiento = new DateTime(2025, 10, 20),
                    TipoVersion = "Estable",
                    Cambios = "Despliegue inicial del sistema",
                    Caracteristicas = "Gestión de pacientes y citas",
                    Correcciones = "Configuración inicial",
                    EsVersionActual = true,
                    RequisitosSistema = "Windows 10/11, SQL Server 2022, .NET 8.0",
                    NotasInstalacion = "Instalación inicial",
                    FechaCreacion = HoraCostaRica.Ahora
                });
            }
            return lista;
        }

        /*
            MÉTODO: GetVersionById
            DESCRIPCIÓN: Obtiene una versión específica por su ID
            VALIDACIÓN: Retorna null si la versión no existe
            USO: Para consultar información detallada de una versión específica
        */
        public VersionInfo GetVersionById(int id)
        {
            VersionInfo version = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_obtener_version_por_id", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@id_version", id);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            version = new VersionInfo
                            {
                                IdVersion = Convert.ToInt32(reader["id_version"]),
                                NumeroVersion = reader["numero_version"]?.ToString() ?? "",
                                NombreVersion = reader["nombre_version"]?.ToString() ?? "",
                                FechaLanzamiento = Convert.ToDateTime(reader["fecha_lanzamiento"]),
                                TipoVersion = reader["tipo_version"]?.ToString() ?? "Estable",
                                Cambios = reader["cambios"]?.ToString() ?? "",
                                Caracteristicas = reader["caracteristicas"]?.ToString() ?? "",
                                Correcciones = reader["correcciones"]?.ToString() ?? "",
                                EsVersionActual = Convert.ToBoolean(reader["es_version_actual"]),
                                RequisitosSistema = reader["requisitos_sistema"]?.ToString() ?? "",
                                NotasInstalacion = reader["notas_instalacion"]?.ToString() ?? "",
                                FechaCreacion = Convert.ToDateTime(reader["fecha_creacion"])
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en GetVersionById: {ex.Message}");
            }
            return version;
        }

        /*
            MÉTODO: GetSistemaInfo
            DESCRIPCIÓN: Obtiene información completa del sistema y su entorno
            INTEGRACIÓN: Combina información de versión con datos del entorno de ejecución
            USO: Para diagnósticos del sistema y reportes técnicos
        */
        public SistemaInfo GetSistemaInfo()
        {
            var versionActual = GetVersionActual();
            return new SistemaInfo
            {
                NombreSistema = "Clínica Dental Dulce Nombre",
                VersionActual = versionActual?.DisplayVersion ?? "1.0.0 - Lanzamiento Inicial",
                FechaCompilacion = GetCompilationDate(),
                Ambiente = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
                Framework = "ASP.NET Core 8.0",
                BaseDatos = "Microsoft SQL Server 2022",
                Servidor = Environment.MachineName,
                FechaServidor = HoraCostaRica.Ahora
            };
        }

        /*
            MÉTODO PRIVADO: GetCompilationDate
            DESCRIPCIÓN: Obtiene la fecha de compilación del ensamblado actual
            RESILIENCIA: Incluye manejo de errores con fecha por defecto
            USO: Para determinar la antigüedad de la compilación en uso
        */
        private DateTime GetCompilationDate()
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var fileInfo = new System.IO.FileInfo(assembly.Location);
                return fileInfo.LastWriteTime;
            }
            catch
            {
                return new DateTime(2025, 10, 20, 10, 0, 0); // Fecha por defecto: 20-10-2025 10:00 AM
            }
        }

        /*
            MÉTODO: GetEstadisticasVersiones
            DESCRIPCIÓN: Genera estadísticas agregadas sobre las versiones del sistema
            ANÁLISIS: Proporciona métricas sobre tipos de versiones y rangos temporales
            USO: Para dashboards administrativos y reportes de evolución del sistema
        */
        public VersionEstadisticas GetEstadisticasVersiones()
        {
            var versiones = GetAllVersiones();
            return new VersionEstadisticas
            {
                TotalVersiones = versiones.Count,
                VersionesEstables = versiones.Count(v => v.TipoVersion == "Estable"),
                VersionesBeta = versiones.Count(v => v.TipoVersion == "Beta"),
                VersionesAlpha = versiones.Count(v => v.TipoVersion == "Alpha"),
                PrimeraVersion = versiones.Min(v => v.FechaLanzamiento),
                UltimaVersion = versiones.Max(v => v.FechaLanzamiento)
            };
        }
    }

    /*
        CLASE: VersionEstadisticas
        DESCRIPCIÓN: Modelo para almacenar estadísticas agregadas de versiones
        PROPIEDADES: Totales por tipo de versión y rangos temporales
        USO: Para transportar datos estadísticos entre capas del sistema
    */
    public class VersionEstadisticas
    {
        public int TotalVersiones { get; set; }
        public int VersionesEstables { get; set; }
        public int VersionesBeta { get; set; }
        public int VersionesAlpha { get; set; }
        public DateTime PrimeraVersion { get; set; }
        public DateTime UltimaVersion { get; set; }
    }
}
