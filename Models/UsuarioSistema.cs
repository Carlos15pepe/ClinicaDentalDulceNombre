namespace ClinicaDentalDulceNombre.Models
{
    public class UsuarioSistema
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Email { get; set; }
        public string Rol { get; set; }
        public int RolId { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? UltimoAcceso { get; set; }

        // Propiedades específicas según el rol
        public int? PacienteId { get; set; }
        public int? DoctorId { get; set; }
        public string Especialidad { get; set; }
        public string Telefono { get; set; }
        public DateTime? FechaNacimiento { get; set; }
        public string Direccion { get; set; }
    }
}