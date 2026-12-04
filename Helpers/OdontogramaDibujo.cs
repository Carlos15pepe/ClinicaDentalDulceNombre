using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Helpers
{
    /*
        HELPER: OdontogramaDibujo
        DESCRIPCIÓN: Geometría y textos del odontograma en SVG (Views/Shared/_Odontograma.cshtml).
                     Toda la lógica está aquí para que la vista solo recorra listas y para poder
                     probarla sin navegador (OdontogramaDibujoTests).
        DISPOSICIÓN (vista de frente, como se mira al paciente):
            permanentes superiores   18 … 11 | 21 … 28
            temporales superiores          55 … 51 | 61 … 65
            temporales inferiores          85 … 81 | 71 … 75
            permanentes inferiores   48 … 41 | 31 … 38
            Las filas que se dibujan dependen de la dentición (P, T o M).
        CADA DIENTE: cuadro de 40×40 con 5 caras: centro = O (oclusal/incisal) y cuatro trapecios.
            Superiores: arriba V (vestibular), abajo L (palatina). Inferiores: arriba L, abajo V.
            Mesial hacia la línea media (OdontogramaHelper.MesialALaDerecha).
    */
    public static class OdontogramaDibujo
    {
        public const int Tamano = 40;          // lado del cuadro de un diente
        public const int Celda = 46;           // ancho reservado por diente
        public const int SeparacionMedia = 16; // espacio en la línea media
        public const int AltoEtiqueta = 20;    // número del diente (deja espacio a la corona, que sobresale del cuadro)
        public const int Margen = 6;
        public const int SeparacionFilas = 10;
        public const int SeparacionMaxilares = 18; // espacio extra en el plano oclusal

        public static int Ancho => 2 * Margen + 16 * Celda + SeparacionMedia;
        public static int CentroX => Ancho / 2;

        public record DienteDibujo(int Numero, int X, int Y, int EtiquetaY, bool Superior, bool MesialALaDerecha);

        public record CaraDibujo(string Cara, string Posicion, string Puntos);

        public record Dibujo(int Ancho, int Alto, int PlanoOclusalY, IReadOnlyList<DienteDibujo> Dientes);

        // Filas en orden de arriba hacia abajo: (cuadrante izquierdo, cuadrante derecho, superior, temporal)
        private static readonly (int Izq, int Der, bool Superior, bool Temporal)[] TodasLasFilas =
        {
            (1, 2, true, false),
            (5, 6, true, true),
            (8, 7, false, true),
            (4, 3, false, false),
        };

        public static Dibujo Calcular(string denticion)
        {
            var filas = TodasLasFilas.Where(f => denticion switch
            {
                OdontogramaDenticion.Permanente => !f.Temporal,
                OdontogramaDenticion.Temporal => f.Temporal,
                _ => true
            }).ToList();

            var dientes = new List<DienteDibujo>();
            var y = Margen;
            var planoOclusal = 0;
            var anteriorSuperior = true;

            foreach (var fila in filas)
            {
                if (anteriorSuperior && !fila.Superior)
                {
                    // Cambio de maxilar: espacio extra y línea del plano oclusal
                    planoOclusal = y + SeparacionMaxilares / 2 - SeparacionFilas / 2;
                    y += SeparacionMaxilares;
                }
                anteriorSuperior = fila.Superior;

                // Superiores: número arriba y diente abajo; inferiores al revés
                var yDiente = fila.Superior ? y + AltoEtiqueta : y;
                var yEtiqueta = fila.Superior ? y + AltoEtiqueta - 8 : y + Tamano + AltoEtiqueta - 3;
                var posiciones = fila.Temporal ? 5 : 8;

                for (var p = 1; p <= posiciones; p++)
                {
                    var desplazamiento = (Celda - Tamano) / 2;
                    var xIzq = CentroX - SeparacionMedia / 2 - p * Celda + desplazamiento;
                    var xDer = CentroX + SeparacionMedia / 2 + (p - 1) * Celda + desplazamiento;
                    dientes.Add(new DienteDibujo(fila.Izq * 10 + p, xIzq, yDiente, yEtiqueta, fila.Superior,
                        OdontogramaHelper.MesialALaDerecha(fila.Izq * 10 + p)));
                    dientes.Add(new DienteDibujo(fila.Der * 10 + p, xDer, yDiente, yEtiqueta, fila.Superior,
                        OdontogramaHelper.MesialALaDerecha(fila.Der * 10 + p)));
                }

                y += AltoEtiqueta + Tamano + SeparacionFilas;
            }

            return new Dibujo(Ancho, y - SeparacionFilas + Margen, planoOclusal, dientes.OrderBy(d => d.Y).ThenBy(d => d.X).ToList());
        }

        // Polígonos en coordenadas locales del diente (0..40); la vista los traslada a (X, Y)
        private const int I = 12, F = 28; // borde del cuadro central
        private static readonly Dictionary<string, string> PuntosPorPosicion = new()
        {
            ["arriba"] = $"0,0 {Tamano},0 {F},{I} {I},{I}",
            ["abajo"] = $"0,{Tamano} {Tamano},{Tamano} {F},{F} {I},{F}",
            ["izquierda"] = $"0,0 {I},{I} {I},{F} 0,{Tamano}",
            ["derecha"] = $"{Tamano},0 {Tamano},{Tamano} {F},{F} {F},{I}",
            ["centro"] = $"{I},{I} {F},{I} {F},{F} {I},{F}",
        };

        public static IReadOnlyList<CaraDibujo> Caras(DienteDibujo d)
        {
            var arriba = d.Superior ? "V" : "L";
            var abajo = d.Superior ? "L" : "V";
            var izquierda = d.MesialALaDerecha ? "D" : "M";
            var derecha = d.MesialALaDerecha ? "M" : "D";
            return new[]
            {
                new CaraDibujo(arriba, "arriba", PuntosPorPosicion["arriba"]),
                new CaraDibujo(abajo, "abajo", PuntosPorPosicion["abajo"]),
                new CaraDibujo(izquierda, "izquierda", PuntosPorPosicion["izquierda"]),
                new CaraDibujo(derecha, "derecha", PuntosPorPosicion["derecha"]),
                new CaraDibujo("O", "centro", PuntosPorPosicion["centro"]),
            };
        }

        // Centro aproximado de cada cara, para la letra (coordenadas locales)
        public static (int X, int Y) CentroCara(string posicion) => posicion switch
        {
            "arriba" => (20, 7),
            "abajo" => (20, 35),
            "izquierda" => (6, 21),
            "derecha" => (34, 21),
            _ => (20, 21)
        };

        // ---------- marcas → clases y textos ----------

        // Letra que se dibuja en la cara para no depender solo del color
        public static string LetraEstado(string codigo) => codigo switch
        {
            OdontogramaEstadoCodigo.Caries => "C",
            OdontogramaEstadoCodigo.Obturacion => "O",
            OdontogramaEstadoCodigo.Sellante => "S",
            OdontogramaEstadoCodigo.Fractura => "F",
            _ => "?"
        };

        public static string ClaseSituacion(string situacion) =>
            situacion == OdontogramaSituacion.PorTratar ? "por-tratar" : "tratado";

        private static int Orden(string codigo)
        {
            for (var i = 0; i < OdontogramaHelper.Estados.Count; i++)
                if (OdontogramaHelper.Estados[i].Codigo == codigo) return i;
            return int.MaxValue;
        }

        // Si una cara tiene varias marcas (ej. caries junto a una obturación) se pinta la que
        // está por tratar; el título lista todas
        public static OdontogramaMarca? MarcaPrincipal(IEnumerable<OdontogramaMarca> marcasDeLaCara) =>
            marcasDeLaCara
                .OrderBy(m => m.Situacion == OdontogramaSituacion.PorTratar ? 0 : 1)
                .ThenBy(m => Orden(m.CodigoEstado))
                .FirstOrDefault();

        public static string DescribirMarca(OdontogramaMarca m)
        {
            var estado = OdontogramaHelper.ObtenerEstado(m.CodigoEstado)?.Nombre ?? m.CodigoEstado;
            var texto = $"{estado} ({OdontogramaHelper.NombreSituacion(m.Situacion)})";
            return string.IsNullOrWhiteSpace(m.Nota) ? texto : $"{texto}: {m.Nota}";
        }

        // Texto del <title> de una cara, ej. "16 · Oclusal: Caries (por tratar)"
        public static string TituloCara(int diente, string cara, IEnumerable<OdontogramaMarca> marcasDeLaCara)
        {
            var nombre = $"{diente} · {OdontogramaHelper.NombreCara(diente, cara)}";
            var lista = marcasDeLaCara.OrderBy(m => Orden(m.CodigoEstado)).Select(DescribirMarca).ToList();
            return lista.Count == 0 ? $"{nombre}: sin hallazgos" : $"{nombre}: {string.Join("; ", lista)}";
        }

        // Texto del <title> del diente completo, ej. "Diente 21: Corona (tratado/existente)"
        public static string TituloDiente(int diente, IEnumerable<OdontogramaMarca> marcasDelDiente)
        {
            var lista = marcasDelDiente.OrderBy(m => Orden(m.CodigoEstado)).Select(DescribirMarca).ToList();
            return lista.Count == 0 ? $"Diente {diente}" : $"Diente {diente}: {string.Join("; ", lista)}";
        }

        // Marcas ordenadas para la tabla de texto que acompaña al dibujo
        public static IEnumerable<OdontogramaMarca> OrdenarParaTabla(IEnumerable<OdontogramaMarca> marcas) =>
            marcas.OrderBy(m => m.NumeroDiente)
                .ThenBy(m => m.Cara is null ? 0 : 1)
                .ThenBy(m => m.Cara is null ? 0 : OdontogramaHelper.Caras.IndexOf(m.Cara[0]))
                .ThenBy(m => Orden(m.CodigoEstado));

        // ---------- catálogo para el editor (wwwroot/js/odontograma.js) ----------

        public record EstadoEditor(string Codigo, string Nombre, string Ambito, string? Fija, string? Letra, int Orden);

        public record DienteEditor(string Denticion, IReadOnlyDictionary<string, string> Caras);

        public record CatalogoEditor(
            IReadOnlyList<EstadoEditor> Estados,
            IReadOnlyDictionary<string, DienteEditor> Dientes,
            IReadOnlyDictionary<string, string> Situaciones,
            int LargoMaximoNota);

        // Lo que el JavaScript necesita para pintar, titular y validar igual que el servidor
        public static CatalogoEditor CrearCatalogoEditor() => new(
            OdontogramaHelper.Estados
                .Select((e, i) => new EstadoEditor(e.Codigo, e.Nombre, e.Ambito, e.SituacionFija,
                    e.EsDeCara ? LetraEstado(e.Codigo) : null, i))
                .ToList(),
            OdontogramaHelper.Dientes.ToDictionary(
                d => d.Numero.ToString(),
                d => new DienteEditor(d.Denticion,
                    OdontogramaHelper.Caras.ToDictionary(c => c.ToString(), c => OdontogramaHelper.NombreCara(d.Numero, c.ToString())))),
            new Dictionary<string, string>
            {
                [OdontogramaSituacion.PorTratar] = OdontogramaHelper.NombreSituacion(OdontogramaSituacion.PorTratar),
                [OdontogramaSituacion.Tratado] = OdontogramaHelper.NombreSituacion(OdontogramaSituacion.Tratado),
            },
            OdontogramaHelper.LargoMaximoNota);

        private static readonly System.Text.Json.JsonSerializerOptions OpcionesCatalogo =
            new() { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };

        // JSON seguro para ponerlo dentro de <script type="application/json"> (escapa < > & ')
        public static string CatalogoEditorJson() =>
            System.Text.Json.JsonSerializer.Serialize(CrearCatalogoEditor(), OpcionesCatalogo);
    }
}
