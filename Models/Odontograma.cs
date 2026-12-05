using System.Text.Json.Serialization;

namespace ClinicaDentalDulceNombre.Models
{
    /*
        MODELOS DEL ODONTOGRAMA (migración 004)
        - Odontograma: cabecera de sp_obtener_odontograma más sus marcas.
        - OdontogramaMarca: una fila de OdontogramaDetalle (también es el formato JSON del editor).
        - OdontogramaResumen: una fila del historial (sp_listar_odontogramas_por_paciente).
        - EstadoOdontograma / DienteFdi: catálogos (ver OdontogramaHelper).
        Códigos: dentición P/T/M, cara O/M/D/V/L (null = diente completo), situación P/T.
    */
    public class Odontograma
    {
        public int IdOdontograma { get; set; }
        public int IdDiagnostico { get; set; }

        // 'P' permanente, 'T' temporal, 'M' mixta
        public string Denticion { get; set; } = OdontogramaDenticion.Permanente;

        // Visibles para el paciente
        public string? Observaciones { get; set; }

        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaModificacion { get; set; }

        // Regla de 24 horas calculada por el servidor SQL (sp_obtener_odontograma)
        public DateTime EditableHasta { get; set; }
        public bool Editable { get; set; }

        public int IdCita { get; set; }
        public DateTime FechaCita { get; set; }
        public int IdPaciente { get; set; }
        public string? PacienteNombre { get; set; }
        public int IdDoctor { get; set; }
        public string? DoctorNombre { get; set; }

        public List<OdontogramaMarca> Marcas { get; set; } = new();
    }

    public class OdontogramaMarca
    {
        [JsonPropertyName("diente")]
        public int NumeroDiente { get; set; }

        // O oclusal/incisal, M mesial, D distal, V vestibular, L lingual/palatina; null = diente completo
        [JsonPropertyName("cara")]
        public string? Cara { get; set; }

        [JsonPropertyName("estado")]
        public string CodigoEstado { get; set; } = string.Empty;

        // 'P' por tratar (rojo), 'T' tratado/existente (azul)
        [JsonPropertyName("situacion")]
        public string Situacion { get; set; } = string.Empty;

        [JsonPropertyName("nota")]
        public string? Nota { get; set; }
    }

    public class OdontogramaResumen
    {
        public int IdOdontograma { get; set; }
        public int IdDiagnostico { get; set; }
        public int IdCita { get; set; }
        public DateTime FechaCita { get; set; }
        public string? DoctorNombre { get; set; }
        public string Denticion { get; set; } = OdontogramaDenticion.Permanente;
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public bool Editable { get; set; }
        public int MarcasPorTratar { get; set; }
        public int MarcasTratadas { get; set; }
    }

    // Pantallas Historial (personal) y MisOdontogramas (paciente)
    public class OdontogramaHistorialVistaModelo
    {
        public int IdPaciente { get; set; }
        public string? PacienteNombre { get; set; }
        public bool EsVistaDelPaciente { get; set; }

        // El primero es el último (por fecha de la cita)
        public List<OdontogramaResumen> Odontogramas { get; set; } = new();

        // Último odontograma completo, para dibujarlo; null si el paciente no tiene
        public Odontograma? Ultimo { get; set; }
    }

    // Campos que envía el formulario del editor (POST /OdontogramaADO/Editar/{idDiagnostico})
    public class OdontogramaEditarFormulario
    {
        public string? Denticion { get; set; }
        public string? Observaciones { get; set; }

        // Marcas en JSON, las escribe wwwroot/js/odontograma.js al enviar
        public string? MarcasJson { get; set; }
    }

    // Pantalla del editor
    public class OdontogramaEditarVistaModelo : OdontogramaEditarFormulario
    {
        public int IdDiagnostico { get; set; }
        public int IdPaciente { get; set; }
        public string? PacienteNombre { get; set; }
        public string? DoctorNombre { get; set; }
        public string? CitaFecha { get; set; }

        // null si el odontograma todavía no existe (se va a crear)
        public int? IdOdontograma { get; set; }
        public DateTime? EditableHasta { get; set; }

        // Precarga desde el último odontograma del paciente (solo al crear)
        public DateTime? PrecargadoDeFechaCita { get; set; }
        public int PrecargadoCantidad { get; set; }

        public bool EsNuevo => IdOdontograma is null;
    }

    // Fila de OdontogramaEstados
    public record EstadoOdontograma(string Codigo, string Nombre, string Ambito, string? SituacionFija)
    {
        public bool EsDeCara => Ambito == OdontogramaAmbito.Cara;
    }

    // Fila de OdontogramaDientes
    public record DienteFdi(int Numero, int Cuadrante, int Posicion, string Denticion, string Maxilar, string Grupo)
    {
        public bool EsSuperior => Maxilar == "S";
        public bool EsTemporal => Denticion == OdontogramaDenticion.Temporal;
    }

    // Respuesta de sp_guardar_odontograma
    public enum ResultadoOdontograma
    {
        Creado = 1,
        Actualizado = 2,
        Error = -1,
        DiagnosticoNoEncontrado = -2,
        PlazoVencido = -3,
        DatosInvalidos = -4
    }

    public static class OdontogramaDenticion
    {
        public const string Permanente = "P";
        public const string Temporal = "T";
        public const string Mixta = "M";
    }

    public static class OdontogramaSituacion
    {
        public const string PorTratar = "P";
        public const string Tratado = "T";
    }

    public static class OdontogramaAmbito
    {
        public const string Cara = "C";
        public const string Diente = "D";
    }

    public static class OdontogramaEstadoCodigo
    {
        public const string Caries = "CARIES";
        public const string Obturacion = "OBTURACION";
        public const string Sellante = "SELLANTE";
        public const string Fractura = "FRACTURA";
        public const string Ausente = "AUSENTE";
        public const string ExtraccionIndicada = "EXTRACCION_INDICADA";
        public const string Corona = "CORONA";
        public const string Endodoncia = "ENDODONCIA";
        public const string Implante = "IMPLANTE";
    }
}
