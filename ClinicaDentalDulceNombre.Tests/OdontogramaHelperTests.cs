using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Tests
{
    // Pruebas unitarias (sin base de datos) del catálogo y las reglas del odontograma.
    // Las mismas reglas del lado SQL se prueban en Integracion/Migracion004OdontogramaTests.
    public class OdontogramaHelperTests
    {
        // Formato compacto "diente:cara:estado:situacion;..." (cara vacía = diente completo)
        private static List<OdontogramaMarca> Marcas(string texto) =>
            texto.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(m => m.Split(':'))
                .Select(p => new OdontogramaMarca
                {
                    NumeroDiente = int.Parse(p[0]),
                    Cara = p[1].Length == 0 ? null : p[1],
                    CodigoEstado = p[2],
                    Situacion = p[3]
                })
                .ToList();

        // ---------- catálogo de dientes ----------

        [Fact]
        public void Dientes_Son52ConLaNumeracionFdi()
        {
            var esperados = new[] { 1, 2, 3, 4 }.SelectMany(c => Enumerable.Range(1, 8).Select(p => c * 10 + p))
                .Concat(new[] { 5, 6, 7, 8 }.SelectMany(c => Enumerable.Range(1, 5).Select(p => c * 10 + p)));

            Assert.Equal(esperados.OrderBy(n => n), OdontogramaHelper.Dientes.Select(d => d.Numero).OrderBy(n => n));
            Assert.Equal(32, OdontogramaHelper.Dientes.Count(d => !d.EsTemporal));
            Assert.Equal(20, OdontogramaHelper.Dientes.Count(d => d.EsTemporal));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10)]
        [InlineData(19)]
        [InlineData(29)]
        [InlineData(39)]
        [InlineData(49)]
        [InlineData(50)]
        [InlineData(56)]
        [InlineData(66)]
        [InlineData(76)]
        [InlineData(86)]
        [InlineData(91)]
        [InlineData(-11)]
        public void EsDienteValido_RechazaNumerosFueraDeFdi(int numero)
        {
            Assert.False(OdontogramaHelper.EsDienteValido(numero));
            Assert.Null(OdontogramaHelper.ObtenerDiente(numero));
        }

        [Theory]
        [InlineData(11, "P", "S", "incisivo")]
        [InlineData(12, "P", "S", "incisivo")]
        [InlineData(13, "P", "S", "canino")]
        [InlineData(24, "P", "S", "premolar")]
        [InlineData(25, "P", "S", "premolar")]
        [InlineData(26, "P", "S", "molar")]
        [InlineData(36, "P", "I", "molar")]
        [InlineData(48, "P", "I", "molar")]
        [InlineData(52, "T", "S", "incisivo")]
        [InlineData(63, "T", "S", "canino")]
        [InlineData(74, "T", "I", "molar")]
        [InlineData(85, "T", "I", "molar")]
        public void ObtenerDiente_ClasificaCadaDiente(int numero, string denticion, string maxilar, string grupo)
        {
            var diente = OdontogramaHelper.ObtenerDiente(numero)!;

            Assert.Equal((denticion, maxilar, grupo), (diente.Denticion, diente.Maxilar, diente.Grupo));
            Assert.Equal(numero / 10, diente.Cuadrante);
            Assert.Equal(numero % 10, diente.Posicion);
        }

        // ---------- catálogo de estados ----------

        [Fact]
        public void Estados_SonLosNueveConSuAmbitoYSituacionFija()
        {
            var esperado = new (string, string, string, string?)[]
            {
                ("CARIES", "Caries", "C", "P"),
                ("OBTURACION", "Obturación", "C", null),
                ("SELLANTE", "Sellante", "C", null),
                ("FRACTURA", "Fractura", "C", "P"),
                ("AUSENTE", "Ausente", "D", "T"),
                ("EXTRACCION_INDICADA", "Extracción indicada", "D", "P"),
                ("CORONA", "Corona", "D", null),
                ("ENDODONCIA", "Endodoncia", "D", null),
                ("IMPLANTE", "Implante", "D", null),
            };

            Assert.Equal(esperado, OdontogramaHelper.Estados.Select(e => (e.Codigo, e.Nombre, e.Ambito, e.SituacionFija)));
        }

        // ---------- nombres de caras y orientación ----------

        [Theory]
        [InlineData(11, "O", "Incisal")]
        [InlineData(13, "O", "Incisal")]
        [InlineData(53, "O", "Incisal")]
        [InlineData(14, "O", "Oclusal")]
        [InlineData(16, "O", "Oclusal")]
        [InlineData(55, "O", "Oclusal")]
        [InlineData(84, "O", "Oclusal")]
        [InlineData(26, "L", "Palatina")]
        [InlineData(61, "L", "Palatina")]
        [InlineData(36, "L", "Lingual")]
        [InlineData(71, "L", "Lingual")]
        [InlineData(16, "M", "Mesial")]
        [InlineData(16, "D", "Distal")]
        [InlineData(46, "V", "Vestibular")]
        public void NombreCara_DependeDelDiente(int diente, string cara, string nombre)
        {
            Assert.Equal(nombre, OdontogramaHelper.NombreCara(diente, cara));
        }

        [Theory]
        [InlineData(19, "O")]
        [InlineData(16, "X")]
        [InlineData(16, "")]
        public void NombreCara_DienteOCaraInvalidos_Lanza(int diente, string cara)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => OdontogramaHelper.NombreCara(diente, cara));
        }

        [Theory]
        [InlineData(11, true)]
        [InlineData(18, true)]
        [InlineData(41, true)]
        [InlineData(51, true)]
        [InlineData(85, true)]
        [InlineData(21, false)]
        [InlineData(38, false)]
        [InlineData(65, false)]
        [InlineData(71, false)]
        public void MesialALaDerecha_MiraHaciaLaLineaMedia(int diente, bool derecha)
        {
            Assert.Equal(derecha, OdontogramaHelper.MesialALaDerecha(diente));
        }

        // ---------- dentición sugerida ----------

        [Theory]
        [InlineData("2023-11-21", "T")]   // 2 años
        [InlineData("2020-11-21", "T")]   // 5 años (cumple 6 al día siguiente)
        [InlineData("2020-11-20", "M")]   // cumple 6 el día de la cita
        [InlineData("2014-11-21", "M")]   // 11 años
        [InlineData("2013-11-21", "M")]   // 12 años
        [InlineData("2013-11-20", "P")]   // cumple 13
        [InlineData("1990-01-01", "P")]
        [InlineData("2027-01-01", "P")]   // fecha de nacimiento posterior a la cita: dato inválido
        [InlineData(null, "P")]           // sin fecha de nacimiento
        public void DenticionSugerida_SegunLaEdadEnLaFechaDeLaCita(string? nacimiento, string esperada)
        {
            var fecha = nacimiento is null ? (DateTime?)null : DateTime.Parse(nacimiento, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(esperada, OdontogramaHelper.DenticionSugerida(fecha, new DateTime(2026, 11, 20, 9, 0, 0)));
        }

        // ---------- plazo de 24 horas ----------

        [Fact]
        public void EsEditable_SoloDuranteLas24HorasDesdeElRegistro()
        {
            var registro = new DateTime(2026, 12, 3, 10, 0, 0);

            Assert.True(OdontogramaHelper.EsEditable(registro, registro));
            Assert.True(OdontogramaHelper.EsEditable(registro, registro.AddHours(23).AddMinutes(59)));
            Assert.False(OdontogramaHelper.EsEditable(registro, registro.AddHours(24)));
            Assert.False(OdontogramaHelper.EsEditable(registro, registro.AddDays(3)));
        }

        // ---------- JSON del editor ----------

        [Fact]
        public void IntentarLeerMarcas_LeeElFormatoDelEditor()
        {
            var json = """[{"diente":16,"cara":"O","estado":"CARIES","situacion":"P","nota":"profunda"},{"diente":21,"cara":null,"estado":"CORONA","situacion":"T"}]""";

            Assert.True(OdontogramaHelper.IntentarLeerMarcas(json, out var marcas, out var error));
            Assert.Null(error);
            Assert.Equal(2, marcas.Count);
            Assert.Equal((16, "O", "CARIES", "P", "profunda"),
                (marcas[0].NumeroDiente, marcas[0].Cara, marcas[0].CodigoEstado, marcas[0].Situacion, marcas[0].Nota));
            Assert.Null(marcas[1].Cara);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("[]")]
        public void IntentarLeerMarcas_VacioEsSinMarcas(string? json)
        {
            Assert.True(OdontogramaHelper.IntentarLeerMarcas(json, out var marcas, out var error));
            Assert.Empty(marcas);
            Assert.Null(error);
        }

        [Theory]
        [InlineData("{")]
        [InlineData("no es json")]
        [InlineData("{\"diente\":16}")]                      // objeto en vez de lista
        [InlineData("[null]")]
        [InlineData("[{\"diente\":\"16\"}]")]               // número como texto
        [InlineData("[{\"diente\":16,}]")]                  // coma final
        [InlineData("[[[[[[1]]]]]]")]                       // demasiado anidado
        public void IntentarLeerMarcas_JsonInvalido_DevuelveFalseSinLanzar(string json)
        {
            Assert.False(OdontogramaHelper.IntentarLeerMarcas(json, out var marcas, out var error));
            Assert.Empty(marcas);
            Assert.Equal("Los datos del odontograma no tienen el formato esperado.", error);
        }

        [Fact]
        public void IntentarLeerMarcas_DemasiadasMarcas_DevuelveFalse()
        {
            var json = "[" + string.Join(",", Enumerable.Repeat("{\"diente\":16}", OdontogramaHelper.MaximoMarcas + 1)) + "]";

            Assert.False(OdontogramaHelper.IntentarLeerMarcas(json, out _, out var error));
            Assert.Contains("demasiadas marcas", error);
        }

        [Fact]
        public void SerializarMarcas_SeLeeIgualDeVuelta()
        {
            var originales = Marcas("16:O:CARIES:P;21::CORONA:T");

            var json = OdontogramaHelper.SerializarMarcas(originales);

            Assert.Contains("\"diente\":16", json);
            Assert.True(OdontogramaHelper.IntentarLeerMarcas(json, out var leidas, out _));
            Assert.Equal(originales.Select(m => (m.NumeroDiente, m.Cara, m.CodigoEstado, m.Situacion)),
                leidas.Select(m => (m.NumeroDiente, m.Cara, m.CodigoEstado, m.Situacion)));
        }

        [Fact]
        public void SerializarMarcas_EscapaHtml()
        {
            var json = OdontogramaHelper.SerializarMarcas(new[]
            {
                new OdontogramaMarca { NumeroDiente = 16, Cara = "O", CodigoEstado = "CARIES", Situacion = "P", Nota = "</script><b>" }
            });

            Assert.DoesNotContain("<", json);
            Assert.DoesNotContain(">", json);
        }

        // ---------- normalización ----------

        [Fact]
        public void NormalizarMarcas_QuitaEspaciosYVaciosANull()
        {
            var marcas = OdontogramaHelper.NormalizarMarcas(new[]
            {
                new OdontogramaMarca { NumeroDiente = 16, Cara = "", CodigoEstado = "CORONA", Situacion = "T", Nota = "   " },
                new OdontogramaMarca { NumeroDiente = 17, Cara = "O", CodigoEstado = "CARIES", Situacion = "P", Nota = "  leve " },
            });

            Assert.Null(marcas[0].Cara);
            Assert.Null(marcas[0].Nota);
            Assert.Equal("leve", marcas[1].Nota);
            Assert.Null(OdontogramaHelper.NormalizarTexto("  "));
            Assert.Equal("Control", OdontogramaHelper.NormalizarTexto(" Control "));
        }

        // ---------- Validar: casos válidos ----------

        [Theory]
        [InlineData("P", "")]
        [InlineData("P", "16:O:CARIES:P;16:M:OBTURACION:T;16:D:SELLANTE:P;16:V:FRACTURA:P;16:L:OBTURACION:P")]
        [InlineData("P", "16:O:CARIES:P;16:O:OBTURACION:T")]          // caries recurrente junto a una obturación
        [InlineData("P", "21::CORONA:T;21::ENDODONCIA:T")]
        [InlineData("P", "48::AUSENTE:T;38::EXTRACCION_INDICADA:P;36::IMPLANTE:P")]
        [InlineData("T", "55:O:CARIES:P;61::CORONA:P")]
        [InlineData("M", "16:O:CARIES:P;55:O:CARIES:P")]
        public void Validar_CasosValidos_NoDevuelveErrores(string denticion, string marcas)
        {
            Assert.Empty(OdontogramaHelper.Validar(denticion, Marcas(marcas), "Control en 6 meses"));
        }

        // ---------- Validar: cada regla de sp_guardar_odontograma (-4) ----------

        [Theory]
        [InlineData("X", "16:O:CARIES:P", "Seleccione la dentición: permanente, temporal o mixta.")]
        [InlineData("P", "19::CORONA:T", "El diente 19 no existe en la numeración FDI.")]
        [InlineData("P", "16:O:DESCONOCIDO:P", "El estado \"DESCONOCIDO\" no existe (diente 16).")]
        [InlineData("P", "16::CARIES:P", "Caries se registra por cara: indique la cara del diente 16.")]
        [InlineData("P", "16:X:CARIES:P", "La cara \"X\" del diente 16 no es válida.")]
        [InlineData("P", "16:OM:CARIES:P", "La cara \"OM\" del diente 16 no es válida.")]
        [InlineData("P", "16:o:CARIES:P", "La cara \"o\" del diente 16 no es válida.")]
        [InlineData("P", "16:O:CORONA:T", "Corona se registra en el diente completo, no en una cara (diente 16).")]
        [InlineData("P", "16:O:CARIES:T", "Caries siempre se registra como por tratar (diente 16).")]
        [InlineData("P", "16:O:FRACTURA:T", "Fractura siempre se registra como por tratar (diente 16).")]
        [InlineData("P", "16::EXTRACCION_INDICADA:T", "Extracción indicada siempre se registra como por tratar (diente 16).")]
        [InlineData("P", "16::AUSENTE:P", "Ausente siempre se registra como tratado/existente (diente 16).")]
        [InlineData("P", "16:O:OBTURACION:X", "Indique si obturación del diente 16 está por tratar o tratado.")]
        [InlineData("P", "55:O:OBTURACION:T", "El diente 55 es temporal y el odontograma es de dentición permanente.")]
        [InlineData("T", "16:O:OBTURACION:T", "El diente 16 es permanente y el odontograma es de dentición temporal.")]
        [InlineData("P", "16:O:CARIES:P;16:O:CARIES:P", "Caries está repetido en el diente 16, cara Oclusal.")]
        [InlineData("P", "21::CORONA:T;21::CORONA:T", "Corona está repetido en el diente 21.")]
        [InlineData("P", "16::AUSENTE:T;16:O:CARIES:P", "El diente 16 está marcado como ausente y no puede tener otras marcas.")]
        [InlineData("P", "16::AUSENTE:T;16::IMPLANTE:T", "El diente 16 está marcado como ausente y no puede tener otras marcas.")]
        public void Validar_CadaReglaDevuelveSuMensaje(string denticion, string marcas, string mensaje)
        {
            Assert.Equal(new[] { mensaje }, OdontogramaHelper.Validar(denticion, Marcas(marcas), null));
        }

        [Fact]
        public void Validar_LargosDeTexto()
        {
            var nota = new OdontogramaMarca
            {
                NumeroDiente = 16, Cara = "O", CodigoEstado = "CARIES", Situacion = "P",
                Nota = new string('a', OdontogramaHelper.LargoMaximoNota + 1)
            };

            var errores = OdontogramaHelper.Validar("P", new[] { nota }, new string('b', OdontogramaHelper.LargoMaximoObservaciones + 1));

            Assert.Equal(new[]
            {
                "Las observaciones no pueden superar los 1000 caracteres.",
                "La nota del diente 16 no puede superar los 200 caracteres."
            }, errores);
            Assert.Empty(OdontogramaHelper.Validar("P",
                new[] { new OdontogramaMarca { NumeroDiente = 16, Cara = "O", CodigoEstado = "CARIES", Situacion = "P", Nota = new string('a', 200) } },
                new string('b', 1000)));
        }

        [Fact]
        public void Validar_EstadoNuloONumeroFaltante_NoLanza()
        {
            var errores = OdontogramaHelper.Validar("P", new[]
            {
                new OdontogramaMarca { NumeroDiente = 16, Cara = "O", CodigoEstado = null!, Situacion = null! },
                new OdontogramaMarca()
            }, null);

            Assert.Contains("El estado \"\" no existe (diente 16).", errores);
            Assert.Contains("El diente 0 no existe en la numeración FDI.", errores);
        }

        [Fact]
        public void Validar_NoRepiteMensajes()
        {
            var errores = OdontogramaHelper.Validar("P", Marcas("16::AUSENTE:T;16:O:CARIES:P;16:M:CARIES:P"), null);

            Assert.Single(errores);
        }
    }
}
