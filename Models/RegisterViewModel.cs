using ClinicaDentalDulceNombre.Helpers;
using System.ComponentModel.DataAnnotations;

namespace ClinicaDentalDulceNombre.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, ErrorMessage = "El nombre no puede tener más de 100 caracteres")]
        [Display(Name = "Nombre Completo")]
        public string Nombre { get; set; }

        // En el registro público la cédula es obligatoria
        [Required(ErrorMessage = "La cédula es obligatoria")]
        [RegularExpression(CedulaHelper.PatronEntrada, ErrorMessage = CedulaHelper.MensajeFormatoInvalido)]
        [Display(Name = "Cédula")]
        public string Cedula { get; set; } = string.Empty;

        [Required(ErrorMessage = "El email es obligatorio")]
        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        [Display(Name = "Correo Electrónico")]
        public string Email { get; set; }

        [Required(ErrorMessage = "El teléfono es obligatorio")]
        [Phone(ErrorMessage = "El formato del teléfono no es válido")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = "La fecha de nacimiento es obligatoria")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Nacimiento")]
        public DateTime FechaNacimiento { get; set; }

        [StringLength(200, ErrorMessage = "La dirección no puede tener más de 200 caracteres")]
        [Display(Name = "Dirección")]
        public string? Direccion { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; }

        [Required(ErrorMessage = "La confirmación de contraseña es obligatoria")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Las contraseñas no coinciden")]
        [Display(Name = "Confirmar Contraseña")]
        public string ConfirmPassword { get; set; }

        // [Required] activa la validación en el navegador (casilla marcada);
        // [DebeSerVerdadero] la exige en el servidor
        [Required(ErrorMessage = "Debe aceptar los términos y condiciones")]
        [DebeSerVerdadero(ErrorMessage = "Debe aceptar los términos y condiciones")]
        [Display(Name = "Términos y condiciones")]
        public bool AceptaTerminos { get; set; }
    }
}