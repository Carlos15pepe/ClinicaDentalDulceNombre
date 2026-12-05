using System.Text.Json;
using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Helpers
{
    /*
        HELPER: OdontogramaHelper
        DESCRIPCIÓN: Catálogos (dientes FDI y estados), nombres de caras y reglas de validación
                     del odontograma. Las reglas son las mismas que aplica sp_guardar_odontograma
                     (migración 004); aquí se validan antes de llamar a la base para mostrar
                     mensajes en español. Si se cambia una regla, cambiarla en ambos lados.
        No usa base de datos (se prueba en OdontogramaHelperTests).
    */
    public static class OdontogramaHelper
    {
        public static readonly TimeSpan PlazoEdicion = TimeSpan.FromHours(24);
        public const int LargoMaximoObservaciones = 1000;
        public const int LargoMaximoNota = 200;

        // Tope de marcas por odontograma (el máximo real es 52 dientes × 24 marcas posibles)
        public const int MaximoMarcas = 1300;

        public const string Caras = "OMDVL";

        // ---------- catálogo de dientes (igual que OdontogramaDientes) ----------

        public static readonly IReadOnlyList<DienteFdi> Dientes = CrearDientes();

        private static readonly Dictionary<int, DienteFdi> DientesPorNumero = Dientes.ToDictionary(d => d.Numero);

        private static List<DienteFdi> CrearDientes()
        {
            var dientes = new List<DienteFdi>();
            for (var cuadrante = 1; cuadrante <= 8; cuadrante++)
            {
                var temporal = cuadrante >= 5;
                var denticion = temporal ? OdontogramaDenticion.Temporal : OdontogramaDenticion.Permanente;
                var maxilar = cuadrante is 1 or 2 or 5 or 6 ? "S" : "I";
                var posiciones = temporal ? 5 : 8;
                for (var posicion = 1; posicion <= posiciones; posicion++)
                {
                    var grupo = posicion <= 2 ? "incisivo"
                        : posicion == 3 ? "canino"
                        : !temporal && posicion <= 5 ? "premolar"
                        : "molar";
                    dientes.Add(new DienteFdi(cuadrante * 10 + posicion, cuadrante, posicion, denticion, maxilar, grupo));
                }
            }
            return dientes;
        }

        public static bool EsDienteValido(int numero) => DientesPorNumero.ContainsKey(numero);

        public static DienteFdi? ObtenerDiente(int numero) => DientesPorNumero.GetValueOrDefault(numero);

        // ¿El diente se puede marcar en un odontograma de esa dentición?
        public static bool PerteneceADenticion(DienteFdi diente, string denticion) =>
            denticion == OdontogramaDenticion.Mixta || diente.Denticion == denticion;

        // ---------- catálogo de estados (igual que OdontogramaEstados) ----------

        public static readonly IReadOnlyList<EstadoOdontograma> Estados = new List<EstadoOdontograma>
        {
            new(OdontogramaEstadoCodigo.Caries,             "Caries",              OdontogramaAmbito.Cara,   OdontogramaSituacion.PorTratar),
            new(OdontogramaEstadoCodigo.Obturacion,         "Obturación",          OdontogramaAmbito.Cara,   null),
            new(OdontogramaEstadoCodigo.Sellante,           "Sellante",            OdontogramaAmbito.Cara,   null),
            new(OdontogramaEstadoCodigo.Fractura,           "Fractura",            OdontogramaAmbito.Cara,   OdontogramaSituacion.PorTratar),
            new(OdontogramaEstadoCodigo.Ausente,            "Ausente",             OdontogramaAmbito.Diente, OdontogramaSituacion.Tratado),
            new(OdontogramaEstadoCodigo.ExtraccionIndicada, "Extracción indicada", OdontogramaAmbito.Diente, OdontogramaSituacion.PorTratar),
            new(OdontogramaEstadoCodigo.Corona,             "Corona",              OdontogramaAmbito.Diente, null),
            new(OdontogramaEstadoCodigo.Endodoncia,         "Endodoncia",          OdontogramaAmbito.Diente, null),
            new(OdontogramaEstadoCodigo.Implante,           "Implante",            OdontogramaAmbito.Diente, null),
        };

        private static readonly Dictionary<string, EstadoOdontograma> EstadosPorCodigo =
            Estados.ToDictionary(e => e.Codigo, StringComparer.Ordinal);

        public static EstadoOdontograma? ObtenerEstado(string? codigo) =>
            codigo is null ? null : EstadosPorCodigo.GetValueOrDefault(codigo);

        // ---------- nombres para mostrar ----------

        // El nombre de la cara depende del diente: Incisal en incisivos y caninos,
        // Palatina en los superiores y Lingual en los inferiores
        public static string NombreCara(int numeroDiente, string cara)
        {
            var diente = ObtenerDiente(numeroDiente)
                ?? throw new ArgumentOutOfRangeException(nameof(numeroDiente), $"Diente {numeroDiente} inexistente");
            return cara switch
            {
                "O" => diente.Grupo is "incisivo" or "canino" ? "Incisal" : "Oclusal",
                "M" => "Mesial",
                "D" => "Distal",
                "V" => "Vestibular",
                "L" => diente.EsSuperior ? "Palatina" : "Lingual",
                _ => throw new ArgumentOutOfRangeException(nameof(cara), $"Cara '{cara}' inválida")
            };
        }

        // En el dibujo (vista de frente) la cara mesial mira hacia la línea media:
        // a la derecha en los cuadrantes 1, 4, 5 y 8; a la izquierda en 2, 3, 6 y 7
        public static bool MesialALaDerecha(int numeroDiente)
        {
            var diente = ObtenerDiente(numeroDiente)
                ?? throw new ArgumentOutOfRangeException(nameof(numeroDiente), $"Diente {numeroDiente} inexistente");
            return diente.Cuadrante is 1 or 4 or 5 or 8;
        }

        public static string NombreSituacion(string situacion) => situacion switch
        {
            OdontogramaSituacion.PorTratar => "por tratar",
            OdontogramaSituacion.Tratado => "tratado/existente",
            _ => situacion
        };

        public static string NombreDenticion(string denticion) => denticion switch
        {
            OdontogramaDenticion.Permanente => "permanente",
            OdontogramaDenticion.Temporal => "temporal",
            OdontogramaDenticion.Mixta => "mixta",
            _ => denticion
        };

        // ---------- dentición sugerida ----------

        // Para un odontograma nuevo sin uno anterior que precargar: según la edad del paciente
        // en la fecha de la cita. Menos de 6 años: temporal; de 6 a 12: mixta; si no, permanente.
        // Es solo el valor inicial del formulario; el doctor lo puede cambiar.
        public static string DenticionSugerida(DateTime? fechaNacimiento, DateTime fecha)
        {
            if (fechaNacimiento is not { } nacimiento || nacimiento > fecha)
                return OdontogramaDenticion.Permanente;

            var edad = fecha.Year - nacimiento.Year;
            if (nacimiento.Date > fecha.Date.AddYears(-edad)) edad--;

            return edad < 6 ? OdontogramaDenticion.Temporal
                : edad < 13 ? OdontogramaDenticion.Mixta
                : OdontogramaDenticion.Permanente;
        }

        // ---------- plazo de edición ----------

        // Mismo criterio que el procedimiento: editable mientras ahora < fecha_registro + 24 h.
        // La decisión final la toma el servidor SQL (respuesta -3); esto es para la interfaz.
        public static bool EsEditable(DateTime fechaRegistro, DateTime ahora) => ahora < fechaRegistro + PlazoEdicion;

        // ---------- JSON del editor ----------

        private static readonly JsonSerializerOptions OpcionesJson = new()
        {
            PropertyNameCaseInsensitive = false,
            AllowTrailingCommas = false,
            ReadCommentHandling = JsonCommentHandling.Disallow,
            MaxDepth = 4
        };

        // Lee las marcas que envía el editor (campo oculto MarcasJson). Vacío = sin marcas.
        // Nunca lanza excepción: si el JSON no es válido devuelve false con un mensaje en español.
        public static bool IntentarLeerMarcas(string? json, out List<OdontogramaMarca> marcas, out string? error)
        {
            marcas = new List<OdontogramaMarca>();
            error = null;
            if (string.IsNullOrWhiteSpace(json)) return true;

            try
            {
                var leidas = JsonSerializer.Deserialize<List<OdontogramaMarca?>>(json, OpcionesJson);
                if (leidas is null || leidas.Any(m => m is null))
                {
                    error = "Los datos del odontograma no tienen el formato esperado.";
                    return false;
                }
                if (leidas.Count > MaximoMarcas)
                {
                    error = $"El odontograma tiene demasiadas marcas (máximo {MaximoMarcas}).";
                    return false;
                }
                marcas = leidas!;
                return true;
            }
            catch (JsonException)
            {
                error = "Los datos del odontograma no tienen el formato esperado.";
                return false;
            }
        }

        public static string SerializarMarcas(IEnumerable<OdontogramaMarca> marcas) =>
            JsonSerializer.Serialize(marcas);

        // ---------- normalización y validación ----------

        // Quita espacios de notas y observaciones y convierte el texto vacío en null (como el procedimiento)
        public static string? NormalizarTexto(string? texto) =>
            string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        public static List<OdontogramaMarca> NormalizarMarcas(IEnumerable<OdontogramaMarca> marcas) =>
            marcas.Select(m => new OdontogramaMarca
            {
                NumeroDiente = m.NumeroDiente,
                Cara = string.IsNullOrEmpty(m.Cara) ? null : m.Cara,
                CodigoEstado = m.CodigoEstado,
                Situacion = m.Situacion,
                Nota = NormalizarTexto(m.Nota)
            }).ToList();

        /*
            MÉTODO: Validar
            DESCRIPCIÓN: Mismas reglas que sp_guardar_odontograma (respuesta -4) más los largos de texto.
            RETORNO: lista de errores en español (vacía si todo es válido), sin repetidos.
            Las marcas deben venir normalizadas (NormalizarMarcas).
        */
        public static List<string> Validar(string? denticion, IReadOnlyCollection<OdontogramaMarca> marcas, string? observaciones)
        {
            var errores = new List<string>();

            var denticionValida = denticion is OdontogramaDenticion.Permanente or OdontogramaDenticion.Temporal or OdontogramaDenticion.Mixta;
            if (!denticionValida)
                errores.Add("Seleccione la dentición: permanente, temporal o mixta.");

            if (observaciones is not null && observaciones.Length > LargoMaximoObservaciones)
                errores.Add($"Las observaciones no pueden superar los {LargoMaximoObservaciones} caracteres.");

            if (marcas.Count > MaximoMarcas)
                errores.Add($"El odontograma tiene demasiadas marcas (máximo {MaximoMarcas}).");

            foreach (var marca in marcas)
            {
                var diente = ObtenerDiente(marca.NumeroDiente);
                if (diente is null)
                {
                    errores.Add($"El diente {marca.NumeroDiente} no existe en la numeración FDI.");
                    continue;
                }

                var estado = ObtenerEstado(marca.CodigoEstado);
                if (estado is null)
                {
                    errores.Add($"El estado \"{marca.CodigoEstado}\" no existe (diente {diente.Numero}).");
                    continue;
                }

                if (estado.EsDeCara)
                {
                    if (marca.Cara is null)
                        errores.Add($"{estado.Nombre} se registra por cara: indique la cara del diente {diente.Numero}.");
                    else if (marca.Cara.Length != 1 || !Caras.Contains(marca.Cara[0]))
                        errores.Add($"La cara \"{marca.Cara}\" del diente {diente.Numero} no es válida.");
                }
                else if (marca.Cara is not null)
                {
                    errores.Add($"{estado.Nombre} se registra en el diente completo, no en una cara (diente {diente.Numero}).");
                }

                if (marca.Situacion is not (OdontogramaSituacion.PorTratar or OdontogramaSituacion.Tratado))
                    errores.Add($"Indique si {estado.Nombre.ToLowerInvariant()} del diente {diente.Numero} está por tratar o tratado.");
                else if (estado.SituacionFija is { } fija && marca.Situacion != fija)
                    errores.Add($"{estado.Nombre} siempre se registra como {NombreSituacion(fija)} (diente {diente.Numero}).");

                if (denticionValida && !PerteneceADenticion(diente, denticion!))
                    errores.Add($"El diente {diente.Numero} es {NombreDenticion(diente.Denticion)} y el odontograma es de dentición {NombreDenticion(denticion!)}.");

                if (marca.Nota is not null && marca.Nota.Length > LargoMaximoNota)
                    errores.Add($"La nota del diente {diente.Numero} no puede superar los {LargoMaximoNota} caracteres.");
            }

            // Marca repetida: mismo diente, cara y estado
            foreach (var repetida in marcas
                .GroupBy(m => (m.NumeroDiente, m.Cara, m.CodigoEstado))
                .Where(g => g.Count() > 1)
                .Select(g => g.Key))
            {
                var nombre = ObtenerEstado(repetida.CodigoEstado)?.Nombre ?? repetida.CodigoEstado;
                var cara = repetida.Cara is { Length: 1 } && EsDienteValido(repetida.NumeroDiente) && Caras.Contains(repetida.Cara[0])
                    ? $", cara {NombreCara(repetida.NumeroDiente, repetida.Cara)}"
                    : string.Empty;
                errores.Add($"{nombre} está repetido en el diente {repetida.NumeroDiente}{cara}.");
            }

            // Un diente ausente no puede tener otras marcas (para un implante se marca solo Implante)
            var ausentes = marcas.Where(m => m.CodigoEstado == OdontogramaEstadoCodigo.Ausente)
                .Select(m => m.NumeroDiente).ToHashSet();
            foreach (var numero in marcas
                .Where(m => ausentes.Contains(m.NumeroDiente) && m.CodigoEstado != OdontogramaEstadoCodigo.Ausente)
                .Select(m => m.NumeroDiente).Distinct().OrderBy(n => n))
            {
                errores.Add($"El diente {numero} está marcado como ausente y no puede tener otras marcas.");
            }

            return errores.Distinct().ToList();
        }
    }
}
