namespace ClinicaDentalDulceNombre.Models
{
    // Resultado de guardar, actualizar o cambiar el estado de una cita (migración 007).
    // CitaADORepository traduce los códigos de cada procedimiento, que no coinciden entre sí.
    public enum ResultadoCita
    {
        Ok,
        TraslapeDoctor,
        TraslapePaciente,
        FechaEnElPasado,
        DuracionInvalida,
        NoEncontrada,
        PacienteODoctorNoDisponible,
        Error
    }

    public static class ResultadoCitaMensajes
    {
        // Mensajes para el formulario; nunca el detalle técnico del error
        public static string Mensaje(ResultadoCita resultado, bool esPaciente = false) => resultado switch
        {
            ResultadoCita.Ok => "Cita guardada exitosamente.",
            ResultadoCita.TraslapeDoctor =>
                "El doctor ya tiene otra cita en ese horario. Elija otra hora u otro doctor.",
            ResultadoCita.TraslapePaciente => esPaciente
                ? "Usted ya tiene otra cita en ese horario."
                : "El paciente ya tiene otra cita en ese horario (puede ser con otro doctor).",
            ResultadoCita.FechaEnElPasado => "No se pueden agendar citas en el pasado. Elija una fecha y hora futuras.",
            ResultadoCita.DuracionInvalida => "Seleccione una duración válida para la cita.",
            ResultadoCita.NoEncontrada => "La cita no existe.",
            ResultadoCita.PacienteODoctorNoDisponible => "El paciente o el doctor seleccionado no existe o no está activo.",
            _ => "No se pudo guardar la cita. Intente nuevamente."
        };
    }
}
