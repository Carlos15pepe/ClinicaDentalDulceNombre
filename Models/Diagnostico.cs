using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ClinicaDentalDulceNombre.Models
{
    public class Diagnostico
    {
        public int IdDiagnostico { get; set; }

        [Required(ErrorMessage = "La cita es requerida")]
        [Display(Name = "Cita")]
        public int IdCita { get; set; }

        [Required(ErrorMessage = "El paciente es requerido")]
        public int IdPaciente { get; set; }

        [Required(ErrorMessage = "El doctor es requerido")]
        public int IdDoctor { get; set; }

        [Display(Name = "Tratamiento")]
        public int? IdTratamiento { get; set; }

        [Display(Name = "Comentarios")]
        [StringLength(2000, ErrorMessage = "El comentario no puede exceder 2000 caracteres")]
        public string? Comentario { get; set; }

        [Display(Name = "Costo Estimado")]
        [Range(0, 999999.99, ErrorMessage = "El costo debe ser un valor positivo")]
        public decimal? Costo { get; set; }

        [Display(Name = "Ruta de Imagen")]
        public string? Imagen { get; set; }

        // CORRECCIÓN: Propiedad para subir archivos - MEJOR NOMBRE
        [Display(Name = "Imagen del Diagnóstico")]
        [DataType(DataType.Upload)]
        public IFormFile? ArchivoImagen { get; set; }  

        [Display(Name = "Fecha de Diagnóstico")]
        public DateTime FechaDiagnostico { get; set; }

        // Propiedades para mostrar en vistas
        [Display(Name = "Paciente")]
        public string? PacienteNombre { get; set; }

        [Display(Name = "Doctor")]
        public string? DoctorNombre { get; set; }

        [Display(Name = "Especialidad")]
        public string? DoctorEspecialidad { get; set; }

        [Display(Name = "Tratamiento")]
        public string? TratamientoNombre { get; set; }

        // El tratamiento es opcional (migración 005): texto único para vistas y reportes
        public const string TextoSinTratamiento = "Sin tratamiento";

        public bool TieneTratamiento => IdTratamiento.HasValue && !string.IsNullOrWhiteSpace(TratamientoNombre);

        public string TratamientoParaMostrar => TieneTratamiento ? TratamientoNombre! : TextoSinTratamiento;

        [Display(Name = "Fecha de Cita")]
        public string? CitaFecha { get; set; }

        [Display(Name = "Motivo de Cita")]
        public string? CitaMotivo { get; set; }
    }
}