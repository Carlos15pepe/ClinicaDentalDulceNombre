using ClinicaDentalDulceNombre.Helpers;
using System.ComponentModel.DataAnnotations;

namespace ClinicaDentalDulceNombre.Models
{
    public class Paciente
    {
        public int Paciente_id { get; set; }
        public int Rol_id { get; set; }

        // Obligatorio: Pacientes.nombre es NOT NULL; sin esto un nombre vacío llegaba al SP y fallaba
        [Required(ErrorMessage = "El nombre es obligatorio")]
        public string? Nombre { get; set; }

        // Cédula física costarricense (opcional). Se guarda solo con dígitos.
        [Display(Name = "Cédula")]
        [RegularExpression(CedulaHelper.PatronEntrada, ErrorMessage = CedulaHelper.MensajeFormatoInvalido)]
        public string? Cedula { get; set; }

        // Cédula con formato X-XXXX-XXXX para mostrar en vistas
        public string CedulaFormateada => CedulaHelper.Formatear(Cedula);

        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public DateTime? Fecha_nacimiento { get; set; }
        public string? Direccion { get; set; }
        public bool Activo { get; set; } = true;

        // Propiedad para mostrar en vistas
        public string? Rol_nombre { get; set; }
    }
}