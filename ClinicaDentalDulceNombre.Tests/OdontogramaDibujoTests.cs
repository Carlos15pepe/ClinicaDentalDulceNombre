using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Tests
{
    // Geometría y textos del dibujo SVG, sin navegador ni base de datos
    public class OdontogramaDibujoTests
    {
        private static OdontogramaDibujo.DienteDibujo Diente(string denticion, int numero) =>
            OdontogramaDibujo.Calcular(denticion).Dientes.Single(d => d.Numero == numero);

        private static OdontogramaMarca M(int diente, string? cara, string estado, string situacion, string? nota = null) =>
            new() { NumeroDiente = diente, Cara = cara, CodigoEstado = estado, Situacion = situacion, Nota = nota };

        [Theory]
        [InlineData("P", 32)]
        [InlineData("T", 20)]
        [InlineData("M", 52)]
        public void Calcular_DibujaLosDientesDeLaDenticion(string denticion, int cantidad)
        {
            var dibujo = OdontogramaDibujo.Calcular(denticion);

            Assert.Equal(cantidad, dibujo.Dientes.Count);
            Assert.All(dibujo.Dientes, d =>
            {
                var info = OdontogramaHelper.ObtenerDiente(d.Numero)!;
                Assert.True(OdontogramaHelper.PerteneceADenticion(info, denticion));
            });
        }

        [Theory]
        [InlineData("P")]
        [InlineData("T")]
        [InlineData("M")]
        public void Calcular_LosDientesNoSeSuperponenYCabenEnElLienzo(string denticion)
        {
            var dibujo = OdontogramaDibujo.Calcular(denticion);

            foreach (var fila in dibujo.Dientes.GroupBy(d => d.Y))
            {
                var xs = fila.Select(d => d.X).OrderBy(x => x).ToList();
                Assert.All(xs.Zip(xs.Skip(1)), par => Assert.True(par.Second - par.First >= OdontogramaDibujo.Tamano));
            }
            Assert.All(dibujo.Dientes, d =>
            {
                Assert.InRange(d.X, 0, dibujo.Ancho - OdontogramaDibujo.Tamano);
                Assert.InRange(d.Y, 0, dibujo.Alto - OdontogramaDibujo.Tamano);
                Assert.InRange(d.EtiquetaY, 0, dibujo.Alto);
            });
            Assert.InRange(dibujo.PlanoOclusalY, 1, dibujo.Alto - 1);
        }

        [Fact]
        public void Calcular_DisposicionDeFrente()
        {
            var centro = OdontogramaDibujo.CentroX;

            // Cuadrantes 1, 4, 5, 8 a la izquierda de la línea media; 2, 3, 6, 7 a la derecha
            Assert.True(Diente("M", 11).X < centro && Diente("M", 21).X > centro);
            Assert.True(Diente("M", 41).X < centro && Diente("M", 31).X > centro);
            Assert.True(Diente("M", 51).X < centro && Diente("M", 61).X > centro);
            Assert.True(Diente("M", 81).X < centro && Diente("M", 71).X > centro);

            // Los incisivos centrales junto a la línea media, simétricos; los molares en los extremos
            Assert.Equal(centro - Diente("M", 11).X, Diente("M", 21).X + OdontogramaDibujo.Tamano - centro);
            Assert.Equal(Diente("M", 18).X, Diente("M", 48).X);
            Assert.True(Diente("M", 18).X < Diente("M", 17).X);
            Assert.Equal(Diente("M", 11).X, Diente("M", 51).X); // los temporales se alinean desde la línea media

            // Filas de arriba hacia abajo: permanentes sup., temporales sup., temporales inf., permanentes inf.
            Assert.True(Diente("M", 16).Y < Diente("M", 55).Y);
            Assert.True(Diente("M", 55).Y < Diente("M", 85).Y);
            Assert.True(Diente("M", 85).Y < Diente("M", 46).Y);
            var plano = OdontogramaDibujo.Calcular("M").PlanoOclusalY;
            Assert.True(Diente("M", 55).Y + OdontogramaDibujo.Tamano < plano && plano < Diente("M", 85).Y);

            // Número arriba en los superiores, abajo en los inferiores
            Assert.True(Diente("M", 16).EtiquetaY < Diente("M", 16).Y);
            Assert.True(Diente("M", 46).EtiquetaY > Diente("M", 46).Y + OdontogramaDibujo.Tamano);
        }

        [Theory]
        // diente, arriba, abajo, izquierda, derecha
        [InlineData(16, "V", "L", "D", "M")] // superior derecho del paciente: mesial hacia la línea media (derecha)
        [InlineData(26, "V", "L", "M", "D")]
        [InlineData(36, "L", "V", "M", "D")] // inferior: lingual arriba, hacia el plano oclusal
        [InlineData(46, "L", "V", "D", "M")]
        [InlineData(55, "V", "L", "D", "M")]
        [InlineData(75, "L", "V", "M", "D")]
        public void Caras_SeUbicanSegunMaxilarYLadoDeLaLineaMedia(int numero, string arriba, string abajo, string izquierda, string derecha)
        {
            var caras = OdontogramaDibujo.Caras(Diente("M", numero)).ToDictionary(c => c.Posicion, c => c.Cara);

            Assert.Equal(arriba, caras["arriba"]);
            Assert.Equal(abajo, caras["abajo"]);
            Assert.Equal(izquierda, caras["izquierda"]);
            Assert.Equal(derecha, caras["derecha"]);
            Assert.Equal("O", caras["centro"]);
        }

        [Fact]
        public void MarcaPrincipal_PrefiereLoPorTratar()
        {
            var principal = OdontogramaDibujo.MarcaPrincipal(new[]
            {
                M(16, "O", "OBTURACION", "T"),
                M(16, "O", "CARIES", "P"),
            });

            Assert.Equal("CARIES", principal!.CodigoEstado);
            Assert.Null(OdontogramaDibujo.MarcaPrincipal(Array.Empty<OdontogramaMarca>()));
        }

        [Fact]
        public void Titulos_DescribenTodasLasMarcas()
        {
            var marcas = new[] { M(16, "O", "OBTURACION", "T"), M(16, "O", "CARIES", "P", "recurrente") };

            Assert.Equal("16 · Oclusal: Caries (por tratar): recurrente; Obturación (tratado/existente)",
                OdontogramaDibujo.TituloCara(16, "O", marcas));
            Assert.Equal("11 · Incisal: sin hallazgos", OdontogramaDibujo.TituloCara(11, "O", Array.Empty<OdontogramaMarca>()));
            Assert.Equal("Diente 21: Corona (tratado/existente); Endodoncia (por tratar)",
                OdontogramaDibujo.TituloDiente(21, new[] { M(21, null, "ENDODONCIA", "P"), M(21, null, "CORONA", "T") }));
            Assert.Equal("Diente 21", OdontogramaDibujo.TituloDiente(21, Array.Empty<OdontogramaMarca>()));
        }

        [Fact]
        public void LetrasYClases()
        {
            Assert.Equal(new[] { "C", "O", "S", "F" },
                new[] { "CARIES", "OBTURACION", "SELLANTE", "FRACTURA" }.Select(OdontogramaDibujo.LetraEstado));
            Assert.Equal("por-tratar", OdontogramaDibujo.ClaseSituacion("P"));
            Assert.Equal("tratado", OdontogramaDibujo.ClaseSituacion("T"));
        }

        [Fact]
        public void OrdenarParaTabla_PorDienteLuegoDienteCompletoYCaras()
        {
            var ordenadas = OdontogramaDibujo.OrdenarParaTabla(new[]
            {
                M(21, null, "CORONA", "T"),
                M(16, "L", "CARIES", "P"),
                M(16, "O", "OBTURACION", "T"),
                M(16, "O", "CARIES", "P"),
                M(16, null, "ENDODONCIA", "T"),
            }).Select(m => $"{m.NumeroDiente}{m.Cara}{m.CodigoEstado}");

            Assert.Equal(new[] { "16ENDODONCIA", "16OCARIES", "16OOBTURACION", "16LCARIES", "21CORONA" }, ordenadas);
        }
    }
}
