namespace ClinicaDentalDulceNombre.Models
{
    // Franja semanal de atención de un doctor (tabla HorariosDoctor, migración 008).
    // Un doctor puede tener varias franjas el mismo día, sin traslaparse.
    public class HorarioDoctor
    {
        public int Horario_id { get; set; }
        public int Doctor_id { get; set; }

        // En la base: 0 = domingo ... 6 = sábado, los mismos valores que DayOfWeek
        public DayOfWeek Dia_semana { get; set; }

        public TimeSpan Hora_inicio { get; set; }
        public TimeSpan Hora_fin { get; set; }
    }

    // Resultado de guardar o eliminar una franja (migración 009).
    // HorarioDoctorADORepository traduce los códigos: -2 no significa lo mismo al guardar que al eliminar.
    public enum ResultadoHorario
    {
        Ok,
        Traslape,
        Error,
        DoctorNoDisponible,
        DatosInvalidos,
        NoEncontrada
    }

    public static class ResultadoHorarioMensajes
    {
        // Mensajes para el usuario; nunca el detalle técnico del error
        public static string Mensaje(ResultadoHorario resultado) => resultado switch
        {
            ResultadoHorario.Ok => "El horario se actualizó correctamente.",
            ResultadoHorario.Traslape =>
                "La franja se traslapa con otra franja del doctor ese mismo día. Elija otras horas.",
            ResultadoHorario.DoctorNoDisponible => "El doctor seleccionado no existe o no está activo.",
            ResultadoHorario.DatosInvalidos =>
                "Seleccione un día válido y una hora de fin posterior a la hora de inicio.",
            ResultadoHorario.NoEncontrada => "La franja de horario no existe.",
            _ => "No se pudo actualizar el horario. Intente nuevamente."
        };
    }
}
