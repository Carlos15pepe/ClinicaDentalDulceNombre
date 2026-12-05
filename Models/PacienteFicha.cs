namespace ClinicaDentalDulceNombre.Models
{
    // Ficha del paciente para el personal (GET /PacienteADO/Details/{id}):
    // datos personales, diagnósticos con su odontograma y el último odontograma dibujado.
    public class PacienteFichaVistaModelo
    {
        public Paciente Paciente { get; set; } = new();

        // Ordenados del más reciente al más antiguo (sp_obtener_diagnosticos_por_paciente)
        public List<Diagnostico> Diagnosticos { get; set; } = new();

        // Odontograma de cada diagnóstico (clave: id del diagnóstico); los que no están no tienen
        public Dictionary<int, OdontogramaResumen> OdontogramaPorDiagnostico { get; set; } = new();

        public int CantidadOdontogramas => OdontogramaPorDiagnostico.Count;

        // Último odontograma (por fecha de la cita), para dibujarlo; null si no tiene
        public Odontograma? UltimoOdontograma { get; set; }

        // true si falló la consulta de diagnósticos u odontogramas: la ficha se muestra igual con un aviso
        public bool ErrorAlCargarHistorial { get; set; }

        // Edad cumplida a la fecha indicada; null sin fecha de nacimiento o si es posterior
        public static int? CalcularEdad(DateTime? fechaNacimiento, DateTime hoy)
        {
            if (fechaNacimiento is not { } nacimiento || nacimiento.Date > hoy.Date)
                return null;

            var edad = hoy.Year - nacimiento.Year;
            if (nacimiento.Date > hoy.Date.AddYears(-edad))
                edad--;
            return edad;
        }
    }
}
