using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Base de datos temporal en LocalDB para las pruebas de integración.
    // Se crea una vez por ejecución de pruebas con Database/esquema_inicial.sql más todas las
    // migraciones de Database/migraciones/ en orden, y se elimina al terminar.
    // NUNCA toca bdClinicaDental: solo se conecta a (localdb)\MSSQLLocalDB, solo crea/borra
    // bases llamadas ClinicaPrueba_<8 hex>_tmp y rechaza scripts que sigan apuntando a la base real.
    public sealed class BaseDatosTemporalFixture : IDisposable
    {
        public const string Servidor = @"(localdb)\MSSQLLocalDB";
        public const string VariableOmitir = "CLINICA_OMITIR_INTEGRACION";

        private static readonly Lazy<string?> MotivoNoDisponible = new(DetectarMotivoNoDisponible);

        // null si LocalDB está disponible; si no, el motivo (se usa como texto de Skip)
        public static string? MotivoOmision => MotivoNoDisponible.Value;

        public string NombreBase { get; }
        public string CadenaConexion { get; }
        public IReadOnlyList<string> ScriptsAplicados { get; }

        public BaseDatosTemporalFixture()
        {
            if (MotivoOmision is not null)
            {
                // xUnit crea el fixture aunque todas las pruebas estén omitidas (HechoIntegracion):
                // no se crea nada y no se lanza excepción, para que se reporten como omitidas y no como fallidas
                NombreBase = string.Empty;
                CadenaConexion = string.Empty;
                ScriptsAplicados = Array.Empty<string>();
                return;
            }

            NombreBase = ScriptSql.NuevoNombreTemporal();
            CadenaConexion = CrearCadena(NombreBase);

            EliminarBasesHuerfanas();
            using (var master = AbrirMaster())
            {
                Ejecutar(master, $"CREATE DATABASE [{NombreBase}];");
            }

            var aplicados = new List<string>();
            try
            {
                var scripts = new List<string> { Path.Combine(RutaDatabase, "esquema_inicial.sql") };
                scripts.AddRange(RutasMigraciones());

                foreach (var ruta in scripts)
                {
                    AplicarScript(ruta);
                    aplicados.Add(Path.GetFileName(ruta));
                }
            }
            catch
            {
                Dispose();
                throw;
            }
            ScriptsAplicados = aplicados;
        }

        // Carpeta Database/ del proyecto web
        public static string RutaDatabase => Path.Combine(BuscarRaizDelProyecto(), "Database");

        // Database/migraciones/*.sql en orden de nombre
        public static IReadOnlyList<string> RutasMigraciones() =>
            Directory.GetFiles(Path.Combine(RutaDatabase, "migraciones"), "*.sql")
                .OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)
                .ToList();

        // Ejecuta un script de Database/ en la base temporal (también sirve para probar que es repetible)
        public void AplicarScript(string ruta) =>
            AplicarTexto(ScriptSql.LeerWindows1252(ruta), Path.GetFileName(ruta));

        // Ejecuta el texto de un script (ej. uno de Database/ con valores cambiados para la prueba)
        public void AplicarTexto(string textoScript, string nombreParaErrores)
        {
            var script = ScriptSql.ApuntarABaseTemporal(textoScript, NombreBase);
            using var conexion = AbrirConexion();
            foreach (var lote in ScriptSql.DividirEnLotes(script))
            {
                try
                {
                    Ejecutar(conexion, lote);
                }
                catch (SqlException ex)
                {
                    throw new InvalidOperationException(
                        $"Falló {nombreParaErrores} en la base temporal: {ex.Message}\n--- Lote ---\n{Recortar(lote)}", ex);
                }
            }
        }

        public SqlConnection AbrirConexion()
        {
            var conexion = new SqlConnection(CadenaConexion);
            conexion.Open();
            return conexion;
        }

        public object? EjecutarEscalar(string sql)
        {
            using var conexion = AbrirConexion();
            using var cmd = new SqlCommand(sql, conexion) { CommandTimeout = 60 };
            return cmd.ExecuteScalar();
        }

        public void Dispose()
        {
            if (!ScriptSql.EsNombreTemporalValido(NombreBase)) return;
            try
            {
                SqlConnection.ClearAllPools();
                using var master = AbrirMaster();
                EliminarBase(master, NombreBase);
            }
            catch
            {
                // Si no se pudo borrar, EliminarBasesHuerfanas la limpia en una próxima ejecución
            }
        }

        // ---------- auxiliares ----------

        private static string CrearCadena(string baseDatos) => new SqlConnectionStringBuilder
        {
            DataSource = Servidor,
            InitialCatalog = baseDatos,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 30
        }.ConnectionString;

        private static SqlConnection AbrirMaster()
        {
            var conexion = new SqlConnection(CrearCadena("master"));
            conexion.Open();
            return conexion;
        }

        private static void Ejecutar(SqlConnection conexion, string sql)
        {
            using var cmd = new SqlCommand(sql, conexion) { CommandTimeout = 120 };
            cmd.ExecuteNonQuery();
        }

        private static void EliminarBase(SqlConnection master, string nombre)
        {
            if (!ScriptSql.EsNombreTemporalValido(nombre))
                throw new InvalidOperationException($"Se intentó borrar una base no temporal: '{nombre}'");

            Ejecutar(master,
                $"IF DB_ID(N'{nombre}') IS NOT NULL BEGIN " +
                $"ALTER DATABASE [{nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{nombre}]; END");
        }

        // Bases temporales que quedaron de ejecuciones interrumpidas (más de 2 horas)
        private static void EliminarBasesHuerfanas()
        {
            using var master = AbrirMaster();
            var nombres = new List<string>();
            using (var cmd = new SqlCommand(
                "SELECT name FROM sys.databases WHERE name LIKE 'ClinicaPrueba[_]%[_]tmp' AND create_date < DATEADD(HOUR, -2, GETDATE())",
                master))
            using (var lector = cmd.ExecuteReader())
            {
                while (lector.Read()) nombres.Add(lector.GetString(0));
            }
            foreach (var nombre in nombres.Where(ScriptSql.EsNombreTemporalValido))
            {
                EliminarBase(master, nombre);
            }
        }

        private static string? DetectarMotivoNoDisponible()
        {
            if (Environment.GetEnvironmentVariable(VariableOmitir) == "1")
                return $"Pruebas de integración omitidas ({VariableOmitir}=1).";
            try
            {
                using var master = AbrirMaster();
                return null;
            }
            catch (Exception ex)
            {
                return $"LocalDB no disponible ({Servidor}): {ex.Message}";
            }
        }

        // Carpeta que contiene ClinicaDentalDulceNombre.csproj (la del proyecto web)
        private static string BuscarRaizDelProyecto()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ClinicaDentalDulceNombre.csproj")))
            {
                dir = dir.Parent;
            }
            return dir?.FullName ?? throw new DirectoryNotFoundException("No se encontró ClinicaDentalDulceNombre.csproj");
        }

        private static string Recortar(string s) => s.Length > 400 ? s[..400] + "…" : s;
    }

    // Todas las clases de integración comparten una sola base temporal y se ejecutan en serie
    [CollectionDefinition(Nombre)]
    public class ColeccionBaseDatosTemporal : ICollectionFixture<BaseDatosTemporalFixture>
    {
        public const string Nombre = "BaseDatosTemporal";
    }

    // [Fact] que se omite (Skip) si LocalDB no está disponible o si CLINICA_OMITIR_INTEGRACION=1
    public sealed class HechoIntegracionAttribute : FactAttribute
    {
        public HechoIntegracionAttribute()
        {
            if (BaseDatosTemporalFixture.MotivoOmision is { } motivo) Skip = motivo;
        }
    }

    // [Theory] con la misma regla de omisión que HechoIntegracion
    public sealed class TeoriaIntegracionAttribute : TheoryAttribute
    {
        public TeoriaIntegracionAttribute()
        {
            if (BaseDatosTemporalFixture.MotivoOmision is { } motivo) Skip = motivo;
        }
    }
}
