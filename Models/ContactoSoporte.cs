using System.ComponentModel.DataAnnotations;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Models
{
    public class ContactoSoporte
    {
        public int IdContacto { get; set; }

        [Required(ErrorMessage = "El nombre es requerido")]
        [Display(Name = "Nombre Completo")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "El email es requerido")]
        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "El asunto es requerido")]
        [Display(Name = "Asunto")]
        public string Asunto { get; set; }

        [Required(ErrorMessage = "El mensaje es requerido")]
        [Display(Name = "Mensaje")]
        public string Mensaje { get; set; }

        [Display(Name = "Módulo del Sistema")]
        public string? ModuloSistema { get; set; }

        [Display(Name = "Prioridad")]
        public string Prioridad { get; set; } = "Media";

        [Display(Name = "Fecha de Contacto")]
        public DateTime FechaContacto { get; set; } = HoraCostaRica.Ahora;

        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Pendiente";
    }
}