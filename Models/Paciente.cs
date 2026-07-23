namespace ClinicaDentalDulceNombre.Models
{
    public class Paciente
    {
        public int Paciente_id { get; set; }
        public int Rol_id { get; set; }
        public string? Nombre { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public DateTime? Fecha_nacimiento { get; set; }
        public string? Direccion { get; set; }
        public bool Activo { get; set; } = true;

        // Propiedad para mostrar en vistas
        public string? Rol_nombre { get; set; }
    }
}