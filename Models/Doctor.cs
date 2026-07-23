namespace ClinicaDentalDulceNombre.Models
{
    public class Doctor
    {
        public int Doctor_id { get; set; }
        public int Rol_id { get; set; }
        public string? Nombre { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Especialidad { get; set; }
        public bool Activo { get; set; } = true;

        // Propiedad para mostrar en vistas
        public string? Rol_nombre { get; set; }
    }
}