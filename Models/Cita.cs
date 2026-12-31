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

        // Duración en minutos (migración 007). null = no vino en el formulario: al crear se usa
        // DuracionPorDefecto y al editar se conserva la actual (por eso no tiene valor inicial).
        public int? Duracion_minutos { get; set; }

        public const int DuracionPorDefecto = 30;

        // Opciones del formulario; la base acepta de 15 a 240 (CK_Citas_duracion_minutos)
        public static readonly IReadOnlyList<int> DuracionesPermitidas = new[] { 15, 30, 45, 60, 90, 120 };

        public int DuracionEfectiva => Duracion_minutos ?? DuracionPorDefecto;

        public DateTime Fecha_fin => Fecha_hora.AddMinutes(DuracionEfectiva);

        // Propiedades para mostrar en vistas
        public string? Paciente_nombre { get; set; }
        public string? Doctor_nombre { get; set; }
        public string? Doctor_especialidad { get; set; }
    }
}
