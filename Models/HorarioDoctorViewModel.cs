using System.ComponentModel.DataAnnotations;

namespace ClinicaDentalDulceNombre.Models
{
    // Datos que envía el formulario para agregar una franja
    public class HorarioFormulario
    {
        [Required]
        public DayOfWeek? Dia { get; set; }

        [Required]
        public TimeSpan? HoraInicio { get; set; }

        [Required]
        public TimeSpan? HoraFin { get; set; }
    }

    // Pantalla DoctorADO/Horario: el doctor, sus franjas y el formulario
    public class HorarioDoctorViewModel
    {
        // Orden y nombres de la semana en pantalla: de lunes a domingo
        public static readonly IReadOnlyList<(DayOfWeek Dia, string Nombre)> DiasSemana = new[]
        {
            (DayOfWeek.Monday, "Lunes"),
            (DayOfWeek.Tuesday, "Martes"),
            (DayOfWeek.Wednesday, "Miércoles"),
            (DayOfWeek.Thursday, "Jueves"),
            (DayOfWeek.Friday, "Viernes"),
            (DayOfWeek.Saturday, "Sábado"),
            (DayOfWeek.Sunday, "Domingo")
        };

        public Doctor Doctor { get; set; } = new();
        public List<HorarioDoctor> Franjas { get; set; } = new();
        public HorarioFormulario Formulario { get; set; } = new();
    }
}
