using System.Diagnostics;
using System.Text.Json;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Tests.Integracion;

namespace ClinicaDentalDulceNombre.Tests
{
    // Ejecuta con Node las pruebas del editor (js/odontograma.test.js) usando el catálogo que genera C#,
    // y comprueba que ninguna secuencia de acciones del editor produce marcas que el servidor rechace.
    // Se omiten si Node no está instalado (no hace falta npm ni paquetes: usa node:test).
    public class OdontogramaJsTests
    {
        private static string CarpetaPruebasJs =>
            Path.Combine(Path.GetDirectoryName(BaseDatosTemporalFixture.RutaDatabase)!, "ClinicaDentalDulceNombre.Tests", "js");

        private static string EscribirCatalogo()
        {
            var ruta = Path.Combine(Path.GetTempPath(), $"catalogo_odontograma_{Guid.NewGuid():N}.json");
            File.WriteAllText(ruta, OdontogramaDibujo.CatalogoEditorJson());
            return ruta;
        }

        private static (int Codigo, string Salida, string Errores) Node(string argumentos, string? catalogo = null)
        {
            var info = new ProcessStartInfo(HechoConNodeAttribute.Ejecutable!, argumentos)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                WorkingDirectory = CarpetaPruebasJs
            };
            if (catalogo is not null) info.Environment["CATALOGO_ODONTOGRAMA"] = catalogo;

            using var proceso = Process.Start(info)!;
            var salida = proceso.StandardOutput.ReadToEndAsync();
            var errores = proceso.StandardError.ReadToEndAsync();
            Assert.True(proceso.WaitForExit(120_000), "Node no terminó en 2 minutos");
            return (proceso.ExitCode, salida.Result, errores.Result);
        }

        [HechoConNode]
        public void ModeloDelEditor_PasaLasPruebasDeNode()
        {
            var catalogo = EscribirCatalogo();
            try
            {
                var (codigo, salida, errores) = Node("--test odontograma.test.js", catalogo);
                Assert.True(codigo == 0, $"node --test falló:\n{salida}\n{errores}");
                Assert.Contains("# fail 0", salida);
            }
            finally
            {
                File.Delete(catalogo);
            }
        }

        [HechoConNode]
        public void Editor_NuncaProduceMarcasQueElServidorRechace()
        {
            var catalogo = EscribirCatalogo();
            try
            {
                var (codigo, salida, errores) = Node($"odontograma.secuencias.js \"{catalogo}\" 2000");
                Assert.True(codigo == 0, errores);

                var pasos = salida.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(3 * 2000, pasos.Length);
                var conMarcas = 0;
                foreach (var linea in pasos)
                {
                    using var paso = JsonDocument.Parse(linea);
                    var denticion = paso.RootElement.GetProperty("denticion").GetString();
                    var json = paso.RootElement.GetProperty("marcas").GetString();

                    Assert.True(OdontogramaHelper.IntentarLeerMarcas(json, out var marcas, out var error), error);
                    var errores2 = OdontogramaHelper.Validar(denticion, OdontogramaHelper.NormalizarMarcas(marcas), null);
                    Assert.True(errores2.Count == 0, $"{denticion} {json}\n{string.Join("\n", errores2)}");
                    if (marcas.Count > 0) conMarcas++;
                }
                Assert.True(conMarcas > pasos.Length / 2, "las secuencias casi no generaron marcas");
            }
            finally
            {
                File.Delete(catalogo);
            }
        }

        [Fact]
        public void CatalogoEditor_CoincideConElHelper()
        {
            var catalogo = OdontogramaDibujo.CrearCatalogoEditor();
            var json = OdontogramaDibujo.CatalogoEditorJson();

            Assert.Equal(OdontogramaHelper.Estados.Select(e => e.Codigo), catalogo.Estados.Select(e => e.Codigo));
            Assert.Equal(52, catalogo.Dientes.Count);
            Assert.Equal("Palatina", catalogo.Dientes["26"].Caras["L"]);
            Assert.Equal("T", catalogo.Dientes["55"].Denticion);
            Assert.Equal("C", catalogo.Estados.Single(e => e.Codigo == "CARIES").Letra);
            Assert.Null(catalogo.Estados.Single(e => e.Codigo == "CORONA").Letra);
            // Nombres en camelCase para JavaScript; las claves de los diccionarios se conservan
            Assert.Contains("\"estados\":[", json);
            Assert.Contains("\"largoMaximoNota\":200", json);
            Assert.Contains("\"26\":{\"denticion\":\"P\"", json);
            Assert.DoesNotContain("<", json);
        }
    }

    // [Fact] que se omite si no se encuentra node en el PATH
    public sealed class HechoConNodeAttribute : FactAttribute
    {
        public static readonly string? Ejecutable = BuscarNode();

        public HechoConNodeAttribute()
        {
            if (Ejecutable is null) Skip = "Node.js no está instalado (no se encontró node en el PATH).";
        }

        private static string? BuscarNode()
        {
            var nombres = OperatingSystem.IsWindows() ? new[] { "node.exe" } : new[] { "node" };
            var rutas = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator);
            return rutas.SelectMany(r => nombres.Select(n => Path.Combine(r.Trim('"'), n))).FirstOrDefault(File.Exists);
        }
    }
}
