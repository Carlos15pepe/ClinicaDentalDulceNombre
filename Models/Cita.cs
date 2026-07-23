namespace ClinicaDentalDulceNombre.Models
{
    public class Cita
    {
        public int Cita_id { get; set; }
        public int Paciente_id { get; set; }
        public int Doctor_id { get; set; }
        public DateTime Fecha_hora { get; set; }
        public string? Motivo { get; set; }
        public string? Estado { get; set; } = "programada";

        // Propiedades para mostrar en vistas
        public string? Paciente_nombre { get; set; }
        public string? Doctor_nombre { get; set; }
        public string? Doctor_especialidad { get; set; }
    }
}
