using System.Globalization;
using System.Text;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using iTextSharp.text;

namespace ClinicaDentalDulceNombre.Tests
{
    // Costos en colones (es-CR) en vistas y PDF; "—" cuando no hay monto.
    public class MonedaHelperTests
    {
        // Ejecuta la acción con otra cultura actual, como en un servidor configurado en inglés
        private static T ConCultura<T>(string cultura, Func<T> accion)
        {
            var anterior = CultureInfo.CurrentCulture;
            var anteriorUi = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultura);
                return accion();
            }
            finally
            {
                CultureInfo.CurrentCulture = anterior;
                CultureInfo.CurrentUICulture = anteriorUi;
            }
        }

        [Fact]
        public void SinMonto_MuestraGuion()
        {
            Assert.Equal("—", MonedaHelper.Formatear(null));
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("es-CR")]
        [InlineData("es-ES")]
        public void ConMonto_SiempreEnColonesConFormatoDeCostaRica(string culturaDelServidor)
        {
            var texto = ConCultura(culturaDelServidor, () => MonedaHelper.Formatear(25000m));

            // "₡25 000,00": signo de colón, miles separados por espacio y coma decimal
            Assert.Matches(@"^₡25\s000,00$", texto);
            Assert.DoesNotContain("$", texto);
        }

        [Fact]
        public void Cero_SeMuestraComoMontoNoComoGuion()
        {
            Assert.Equal("₡0,00", MonedaHelper.Formatear(0m));
            Assert.Matches(@"^₡1\s234\s567,89$", MonedaHelper.Formatear(1234567.891m));
        }

        // ---------- PDF ----------

        [Fact]
        public void Pdf_LaFuenteDelMontoPuedeDibujarElColon()
        {
            var arial = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            var fuente = PdfGeneratorService.FuenteMonto();

            if (File.Exists(arial))
            {
                Assert.True(fuente.BaseFont.CharExists('₡'));
                Assert.Matches(@"^₡25\s000,00$", PdfGeneratorService.TextoMonto(25000m, fuente));
            }
            Assert.Equal("—", PdfGeneratorService.TextoMonto(null, fuente));
        }

        [Fact]
        public void Pdf_ConUnaFuenteSinColon_EscribeCRC()
        {
            var helvetica = FontFactory.GetFont(FontFactory.HELVETICA, 9);
            Assert.False(helvetica.BaseFont.CharExists('₡'));

            Assert.Matches(@"^CRC 25\s000,00$", PdfGeneratorService.TextoMonto(25000m, helvetica));
        }

        [Fact]
        public void Pdf_ReporteDeDiagnosticos_UsaColonesYNoDolares()
        {
            var diagnosticos = new List<Diagnostico>
            {
                new() { IdDiagnostico = 1, FechaDiagnostico = new DateTime(2026, 12, 1), PacienteNombre = "A", Costo = 25000m },
                new() { IdDiagnostico = 2, FechaDiagnostico = new DateTime(2026, 12, 2), PacienteNombre = "B", Costo = null }
            };

            var pdf = ConCultura("en-US", () => new PdfGeneratorService().GenerarReporteDiagnosticos(diagnosticos));
            var contenido = Encoding.Latin1.GetString(pdf);

            Assert.StartsWith("%PDF", contenido);
            Assert.DoesNotContain("$0.00", contenido);
            Assert.DoesNotContain("$25", contenido);
            if (File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf")))
                Assert.Contains("ArialMT", contenido); // fuente incrustada para el signo "₡"
        }
    }
}
