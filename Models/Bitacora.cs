using System;
using System.ComponentModel.DataAnnotations;

namespace ClinicaDentalDulceNombre.Models
{
    public class Bitacora
    {
        public int IdBitacora { get; set; }

        [Display(Name = "Fecha Movimiento")]
        public DateTime FechaMovimiento { get; set; }

        [Display(Name = "Tipo Operación")]
        public string TipoOperacion { get; set; }

        [Display(Name = "Tabla")]
        public string NombreTabla { get; set; }

        [Display(Name = "ID Registro Afectado")]
        public int IdRegistroAfectado { get; set; }

        [Display(Name = "Detalle")]
        public string Detalle { get; set; }

        // Propiedades para filtros
        [Display(Name = "Fecha Inicio")]
        [DataType(DataType.Date)]
        public DateTime? FechaInicio { get; set; }

        [Display(Name = "Fecha Fin")]
        [DataType(DataType.Date)]
        public DateTime? FechaFin { get; set; }

        [Display(Name = "Tipo de Operación")]
        public string? TipoOperacionFiltro { get; set; }

        [Display(Name = "Nombre de Tabla")]
        public string? NombreTablaFiltro { get; set; }
    }
}