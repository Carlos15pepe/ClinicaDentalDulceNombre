using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Tests.Integracion;

namespace ClinicaDentalDulceNombre.Tests
{
    // Toda imagen, hoja de estilos o script local que citan las vistas (src/href="~/...") debe existir en
    // wwwroot. Así se detectó el logo del menú lateral, que apuntaba a images/logo.png (no existe).
    public class RecursosDeVistasTests
    {
        private static string RaizProyecto => Path.GetDirectoryName(BaseDatosTemporalFixture.RutaDatabase)!;

        public static IEnumerable<object[]> Referencias()
        {
            var vistas = Path.Combine(RaizProyecto, "Views");
            var patron = new Regex("(?:src|href)=\"~/(?<ruta>[^\"?#@]+)\"");
            return Directory.EnumerateFiles(vistas, "*.cshtml", SearchOption.AllDirectories)
                .SelectMany(v => patron.Matches(File.ReadAllText(v))
                    .Select(m => (Vista: Path.GetRelativePath(RaizProyecto, v).Replace('\\', '/'), Ruta: m.Groups["ruta"].Value)))
                .Distinct()
                .OrderBy(x => x.Vista).ThenBy(x => x.Ruta)
                .Select(x => new object[] { x.Vista, x.Ruta });
        }

        [Theory]
        [MemberData(nameof(Referencias))]
        public void RecursoCitadoEnLaVista_ExisteEnWwwroot(string vista, string ruta)
        {
            var archivo = Path.Combine(RaizProyecto, "wwwroot", ruta.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(archivo), $"{vista} cita ~/{ruta}, que no existe en wwwroot");
        }

        [Fact]
        public void HayReferenciasQueRevisar_IncluidoElLogoDelMenuLateral()
        {
            var referencias = Referencias().ToList();
            Assert.True(referencias.Count > 10, "El patrón no encontró referencias en las vistas");
            Assert.Contains(referencias, r => (string)r[0] == "Views/Shared/_Layout.cshtml" && (string)r[1] == "images/logo.jpg");
        }
    }
}
