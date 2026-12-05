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

        // Bootstrap 5.3 pinta .bg-primary/.bg-info/... con rgba(..., var(--bs-bg-opacity)). Si una vista o
        // CSS propio los redefine con un color fijo y !important, bg-opacity-10 deja de funcionar y los
        // fondos claros salen sólidos (pasó con el círculo del paciente y "Citas Programadas").
        public static IEnumerable<object[]> ReglasDeFondoDeBootstrap()
        {
            var archivos = Directory.EnumerateFiles(Path.Combine(RaizProyecto, "Views"), "*.cshtml", SearchOption.AllDirectories)
                .Concat(Directory.EnumerateFiles(Path.Combine(RaizProyecto, "Views"), "*.css", SearchOption.AllDirectories))
                .Concat(Directory.EnumerateFiles(Path.Combine(RaizProyecto, "wwwroot", "css"), "*.css", SearchOption.AllDirectories));
            var patron = new Regex(@"\.bg-(primary|secondary|success|info|warning|danger|light|dark)\s*\{(?<cuerpo>[^}]*)\}");
            return archivos
                .SelectMany(a => patron.Matches(File.ReadAllText(a))
                    .Where(m => m.Groups["cuerpo"].Value.Contains("background"))
                    .Select(m => new object[] { Path.GetRelativePath(RaizProyecto, a).Replace('\\', '/'), m.Value }))
                .DefaultIfEmpty(new object[] { "(ninguna)", "" });
        }

        [Theory]
        [MemberData(nameof(ReglasDeFondoDeBootstrap))]
        public void FondoDeBootstrapRedefinido_RespetaBgOpacity(string archivo, string regla)
        {
            Assert.True(regla.Length == 0 || regla.Contains("--bs-bg-opacity"),
                $"{archivo} redefine un fondo de Bootstrap sin --bs-bg-opacity (anula bg-opacity-*):\n{regla}");
        }

        // La imagen del diagnóstico se quitó (el odontograma la reemplaza). Se guardaba en
        // wwwroot/images/diagnosticos, que se sirve sin sesión. La columna Diagnosticos.imagen sigue en
        // la base hasta una migración futura, pero ni las vistas ni el código deben volver a usarla.
        public static IEnumerable<object[]> UsosDeLaImagenDelDiagnostico()
        {
            var patrones = new[]
            {
                "images/diagnosticos", "ArchivoImagen", "eliminarImagen", "reader[\"imagen\"]",
                "AddWithValue(\"@p_imagen\"", "Model.Imagen", ".Imagen ="
            };
            var archivos = new[] { "Views", "Controllers", "Data", "Models", "Helpers", "Services" }
                .SelectMany(c => Directory.EnumerateFiles(Path.Combine(RaizProyecto, c), "*.*", SearchOption.AllDirectories))
                .Where(a => a.EndsWith(".cs") || a.EndsWith(".cshtml"));
            return archivos
                .SelectMany(a => patrones.Where(File.ReadAllText(a).Contains)
                    .Select(p => new object[] { Path.GetRelativePath(RaizProyecto, a).Replace('\\', '/'), p }))
                .DefaultIfEmpty(new object[] { "(ninguno)", "" });
        }

        [Theory]
        [MemberData(nameof(UsosDeLaImagenDelDiagnostico))]
        public void ImagenDelDiagnostico_NoSeUsaEnVistasNiCodigo(string archivo, string patron)
        {
            Assert.True(patron.Length == 0, $"{archivo} todavía usa la imagen del diagnóstico ({patron})");
        }

        [Fact]
        public void ImagenesDeDiagnosticos_ExcluidasDelRepositorio()
        {
            var reglas = File.ReadAllLines(Path.Combine(RaizProyecto, ".gitignore")).Select(l => l.Trim());
            Assert.Contains("wwwroot/images/diagnosticos/", reglas);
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
