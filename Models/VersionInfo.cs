using System;
using System.ComponentModel.DataAnnotations;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Models
{
    public class VersionInfo
    {
        [Key]
        public int IdVersion { get; set; }

        [Required(ErrorMessage = "El número de versión es obligatorio")]
        [StringLength(50, ErrorMessage = "El número de versión no puede exceder 50 caracteres")]
        [Display(Name = "Número de Versión")]
        public string NumeroVersion { get; set; }

        [Required(ErrorMessage = "El nombre de versión es obligatorio")]
        [StringLength(100, ErrorMessage = "El nombre de versión no puede exceder 100 caracteres")]
        [Display(Name = "Nombre de Versión")]
        public string NombreVersion { get; set; }

        [Required(ErrorMessage = "La fecha de lanzamiento es obligatoria")]
        [Display(Name = "Fecha de Lanzamiento")]
        [DataType(DataType.Date)]
        public DateTime FechaLanzamiento { get; set; }

        [StringLength(50, ErrorMessage = "El tipo de versión no puede exceder 50 caracteres")]
        [Display(Name = "Tipo de Versión")]
        public string TipoVersion { get; set; } = "Estable";

        [Display(Name = "Cambios Realizados")]
        [DataType(DataType.MultilineText)]
        public string Cambios { get; set; }

        [Display(Name = "Características Principales")]
        [DataType(DataType.MultilineText)]
        public string Caracteristicas { get; set; }

        [Display(Name = "Correcciones de Errores")]
        [DataType(DataType.MultilineText)]
        public string Correcciones { get; set; }

        [Display(Name = "¿Es Versión Actual?")]
        public bool EsVersionActual { get; set; } = false;

        [Display(Name = "Requisitos del Sistema")]
        [DataType(DataType.MultilineText)]
        public string RequisitosSistema { get; set; }

        [Display(Name = "Notas de Instalación")]
        [DataType(DataType.MultilineText)]
        public string NotasInstalacion { get; set; }

        [Display(Name = "Fecha de Creación")]
        public DateTime FechaCreacion { get; set; } = HoraCostaRica.Ahora;

        // Propiedad de solo lectura para mostrar versión formateada
        [Display(Name = "Versión")]
        public string DisplayVersion => $"{NumeroVersion} - {NombreVersion}";

        // Propiedad para mostrar estado
        [Display(Name = "Estado")]
        public string Estado => EsVersionActual ? "Actual" : "Anterior";

        // Propiedad para mostrar antigüedad
        [Display(Name = "Antigüedad")]
        public string Antiguedad
        {
            get
            {
                var diferencia = HoraCostaRica.Ahora - FechaLanzamiento;
                if (diferencia.TotalDays < 1)
                    return "Hoy";
                if (diferencia.TotalDays < 2)
                    return "Ayer";
                if (diferencia.TotalDays < 30)
                    return $"Hace {diferencia.Days} días";
                if (diferencia.TotalDays < 365)
                    return $"Hace {diferencia.Days / 30} meses";

                return $"Hace {diferencia.Days / 365} años";
            }
        }
    }
}