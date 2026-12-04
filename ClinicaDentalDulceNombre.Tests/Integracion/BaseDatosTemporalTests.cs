using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Verifica que la base temporal queda como producción: esquema inicial + migraciones.
    // También sirve de ejemplo de cómo usar el fixture en pruebas de integración.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class BaseDatosTemporalTests
    {
        private readonly BaseDatosTemporalFixture _bd;

        public BaseDatosTemporalTests(BaseDatosTemporalFixture bd) => _bd = bd;

        private static string RaizDatabase()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ClinicaDentalDulceNombre.csproj")))
                dir = dir.Parent;
            return Path.Combine(dir!.FullName, "Database");
        }

        private static HashSet<string> NombresEnScripts(string tipo) =>
            Directory.GetFiles(RaizDatabase(), "*.sql", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(ScriptSql.LeerWindows1252(f),
                        $@"CREATE\s+{tipo}\s+\[dbo\]\.\[(\w+)\]", RegexOptions.IgnoreCase)
                    .Select(m => m.Groups[1].Value))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        private HashSet<string> NombresEnBase(string sql)
        {
            var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(sql, conexion);
            using var lector = cmd.ExecuteReader();
            while (lector.Read()) nombres.Add(lector.GetString(0));
            return nombres;
        }

        [HechoIntegracion]
        public void SeConectaSoloAUnaBaseTemporalDeLocalDb()
        {
            var cadena = new SqlConnectionStringBuilder(_bd.CadenaConexion);

            Assert.Equal(BaseDatosTemporalFixture.Servidor, cadena.DataSource);
            Assert.True(ScriptSql.EsNombreTemporalValido(cadena.InitialCatalog), cadena.InitialCatalog);
            Assert.Equal(_bd.NombreBase, _bd.EjecutarEscalar("SELECT DB_NAME()"));
        }

        [HechoIntegracion]
        public void AplicaElEsquemaInicialYTodasLasMigracionesEnOrden()
        {
            var migraciones = Directory.GetFiles(Path.Combine(RaizDatabase(), "migraciones"), "*.sql")
                .Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal);

            Assert.Equal(new[] { "esquema_inicial.sql" }.Concat(migraciones!), _bd.ScriptsAplicados);
        }

        [HechoIntegracion]
        public void ExistenTodasLasTablasYProcedimientosDeLosScripts()
        {
            var tablas = NombresEnBase("SELECT name FROM sys.tables");
            var procedimientos = NombresEnBase("SELECT name FROM sys.procedures");

            Assert.Empty(NombresEnScripts("TABLE").Except(tablas));
            Assert.Empty(NombresEnScripts("PROCEDURE").Except(procedimientos));
        }

        [HechoIntegracion]
        public void Migracion001_AgregaCedulaASusRestricciones()
        {
            Assert.Equal(1, _bd.EjecutarEscalar(
                "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Pacientes') AND name = 'cedula'"));
            Assert.Equal(1, _bd.EjecutarEscalar(
                "SELECT COUNT(*) FROM sys.check_constraints WHERE name = 'CK_Pacientes_cedula_formato'"));
        }

        [HechoIntegracion]
        public void Migracion003_AgregaMensajeErrorALosProcedimientosDePacientes()
        {
            var conParametro = NombresEnBase(
                "SELECT OBJECT_NAME(object_id) FROM sys.parameters WHERE name = '@p_mensaje_error' AND is_output = 1");

            Assert.Superset(new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "sp_guardar_paciente", "sp_actualizar_paciente", "sp_registrar_paciente_con_password" }, conParametro);
        }

        [HechoIntegracion]
        public void Migracion002_SeEjecutaEnModoEnsayoSinRegistrarCambios()
        {
            // @solo_simular = 1 por defecto: hace ROLLBACK y no deja movimientos en la bitácora
            Assert.Equal(0, _bd.EjecutarEscalar(
                "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE CAST(detalle AS VARCHAR(100)) LIKE 'Migraci%n 002%'"));
        }

        // Ejemplo de uso con un repositorio real: éxito y -1 con el detalle en el log
        [HechoIntegracion]
        public void RepositorioDePacientes_FuncionaSobreLaBaseTemporal()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = _bd.CadenaConexion })
                .Build();
            var log = new LoggerEnMemoria<PacienteADORepository>();
            var repo = new PacienteADORepository(config, log);
            var idRol = Convert.ToInt32(_bd.EjecutarEscalar(
                "IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE nombre_rol = 'Paciente') " +
                "INSERT INTO dbo.Roles (nombre_rol) VALUES ('Paciente'); " +
                "SELECT id_rol FROM dbo.Roles WHERE nombre_rol = 'Paciente'"));
            var sufijo = Guid.NewGuid().ToString("N")[..8];

            var ok = repo.Insert(new Paciente { Rol_id = idRol, Nombre = "Integración", Email = $"ok.{sufijo}@prueba.local", Activo = true });
            var error = repo.Insert(new Paciente { Rol_id = idRol, Nombre = "Cédula mala", Email = $"mala.{sufijo}@prueba.local", Cedula = "12345", Activo = true });

            Assert.Equal(ResultadoPaciente.Exito, ok);
            Assert.Equal(ResultadoPaciente.Error, error);
            Assert.Contains(log.Mensajes, m => Regex.IsMatch(m,
                @"sp_guardar_paciente devolvió -1: Error 547 en (dbo\.)?sp_guardar_paciente, línea \d+: .*CK_Pacientes_cedula_formato"));
        }
    }

    // Logger mínimo que guarda los mensajes para revisarlos en las pruebas
    public sealed class LoggerEnMemoria<T> : ILogger<T>
    {
        private readonly List<string> _mensajes = new();
        public IReadOnlyList<string> Mensajes { get { lock (_mensajes) return _mensajes.ToList(); } }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (_mensajes) _mensajes.Add(formatter(state, exception));
        }
    }
}
