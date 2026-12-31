using System.ComponentModel.DataAnnotations;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Models
{
    public class AyudaFAQ
    {
        public int IdFAQ { get; set; }

        [Required(ErrorMessage = "La pregunta es requerida")]
        [Display(Name = "Pregunta")]
        public string Pregunta { get; set; }

        [Required(ErrorMessage = "La respuesta es requerida")]
        [Display(Name = "Respuesta")]
        public string Respuesta { get; set; }

        [Required(ErrorMessage = "La categoría es requerida")]
        [Display(Name = "Categoría")]
        public string Categoria { get; set; }

        [Display(Name = "Orden de Visualización")]
        public int Orden { get; set; } = 0;

        [Display(Name = "¿Es activo?")]
        public bool EsActivo { get; set; } = true;

        [Display(Name = "Fecha de Creación")]
        public DateTime FechaCreacion { get; set; } = HoraCostaRica.Ahora;

        // Propiedades para vistas
        public string? CategoriaDisplay { get; set; }
    }

    public class AyudaCategoria
    {
        public string Valor { get; set; }
        public string Texto { get; set; }
    }
}