using System.Text.Json;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Tests.Integracion;

namespace ClinicaDentalDulceNombre.Tests
{
    // Tarea 1.3 (logs de producción): sin URLs fijas ni Console.WriteLine en Program.cs, nivel
    // Warning fuera de desarrollo y ningún dato personal, token ni enlace de recuperación en los logs.
    public class ConfiguracionProduccionTests
    {
        private static string RaizProyecto => Path.GetDirectoryName(BaseDatosTemporalFixture.RutaDatabase)!;

        private static JsonElement LeerJson(string archivo) =>
            JsonDocument.Parse(File.ReadAllText(Path.Combine(RaizProyecto, archivo))).RootElement;

        [Fact]
        public void Program_NoFijaUrlsNiEscribeEnLaConsola()
        {
            var program = File.ReadAllText(Path.Combine(RaizProyecto, "Program.cs"));

            Assert.DoesNotContain("UseUrls", program);
            Assert.DoesNotContain("Console.Write", program);
            Assert.DoesNotContain("SetMinimumLevel", program);
        }

        [Fact]
        public void AppSettings_NivelWarningPorDefecto_EInformationSoloEnDesarrollo()
        {
            Assert.Equal("Warning", LeerJson("appsettings.json").GetProperty("Logging").GetProperty("LogLevel").GetProperty("Default").GetString());
            Assert.Equal("Information", LeerJson("appsettings.Development.json").GetProperty("Logging").GetProperty("LogLevel").GetProperty("Default").GetString());
        }

        [Fact]
        public void AppSettingsDevelopment_ConservaLosPuertosDeDesarrollo()
        {
            var endpoints = LeerJson("appsettings.Development.json").GetProperty("Kestrel").GetProperty("Endpoints");

            Assert.Equal("http://localhost:5237", endpoints.GetProperty("Http").GetProperty("Url").GetString());
            Assert.Equal("https://localhost:7237", endpoints.GetProperty("Https").GetProperty("Url").GetString());
        }

        // Llamadas a _logger.Log*(...) que citan un email, un nombre, un token o el enlace de
        // recuperación. DevelopmentEmailService queda fuera: su trabajo es mostrar el correo que no envía
        // (solo en Information, que en producción no se registra) hasta la tarea 1.5.
        public static IEnumerable<object[]> LogsConDatosPersonales()
        {
            var patron = new Regex(@"_logger\.Log\w*\((?<args>[^;]*)\);");
            var prohibido = new Regex(@"\{\s*(email|userEmail|userName|nombre|token|resetLink)\b|model\.Email|resetLink|user\.Nombre|user\.Email",
                RegexOptions.IgnoreCase);
            return new[] { "Controllers", "Data", "Services", "Helpers" }
                .SelectMany(d => Directory.EnumerateFiles(Path.Combine(RaizProyecto, d), "*.cs", SearchOption.AllDirectories))
                .Where(a => Path.GetFileName(a) != "DevelopmentEmailService.cs")
                .SelectMany(a => patron.Matches(File.ReadAllText(a))
                    .Where(m => prohibido.IsMatch(m.Groups["args"].Value))
                    .Select(m => new object[] { Path.GetRelativePath(RaizProyecto, a).Replace('\\', '/'), m.Value }))
                .DefaultIfEmpty(new object[] { "(ninguno)", "" });
        }

        [Theory]
        [MemberData(nameof(LogsConDatosPersonales))]
        public void Logs_NoRegistranDatosPersonalesNiTokens(string archivo, string llamada)
        {
            Assert.True(archivo == "(ninguno)", $"{archivo}: {llamada}");
        }
    }
}
