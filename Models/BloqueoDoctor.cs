using System.ComponentModel.DataAnnotations;

namespace ClinicaDentalDulceNombre.Models
{
    // Período sin atención de un doctor o de toda la clínica (tabla BloqueosDoctor, migración 008).
    // Fechas en hora de Costa Rica; el fin no se incluye.
    public class BloqueoDoctor
    {
        // Largo de la columna motivo
        public const int LargoMaximoMotivo = 200;

        public int Bloqueo_id { get; set; }

        // null = toda la clínica (por ejemplo un feriado)
        public int? Doctor_id { get; set; }

        public DateTime Fecha_hora_inicio { get; set; }
        public DateTime Fecha_hora_fin { get; set; }
        public string? Motivo { get; set; }

        // Ya terminó, según la hora de Costa Rica (lo calcula sp_listar_bloqueos_doctor)
        public bool Finalizado { get; set; }

        public bool EsDeTodaLaClinica => Doctor_id is null;
    }

    // Resultado de guardar o eliminar un bloqueo (migración 010).
    // BloqueoDoctorADORepository traduce los códigos: -2 no significa lo mismo al guardar que al eliminar.
    public enum ResultadoBloqueo
    {
        Ok,
        Traslape,
        Error,
        DoctorNoDisponible,
        FechasInvalidas,
        MotivoInvalido,
        NoEncontrado
    }

    public static class ResultadoBloqueoMensajes
    {
        // Mensajes para el usuario; nunca el detalle técnico del error
        public static string Mensaje(ResultadoBloqueo resultado, bool todaLaClinica = false) => resultado switch
        {
            ResultadoBloqueo.Ok => "Los bloqueos se actualizaron correctamente.",
            ResultadoBloqueo.Traslape => todaLaClinica
                ? "El bloqueo se traslapa con otro bloqueo de toda la clínica. Elija otras fechas."
                : "El bloqueo se traslapa con otro bloqueo del doctor. Elija otras fechas.",
            ResultadoBloqueo.DoctorNoDisponible => "El doctor seleccionado no existe o no está activo.",
            ResultadoBloqueo.FechasInvalidas =>
                "Indique la fecha y hora de inicio y una fecha y hora de fin posterior al inicio.",
            ResultadoBloqueo.MotivoInvalido =>
                "Escriba el motivo del bloqueo (máximo 200 caracteres).",
            ResultadoBloqueo.NoEncontrado => "El bloqueo no existe.",
            _ => "No se pudieron actualizar los bloqueos. Intente nuevamente."
        };
    }

    // Datos que envía el formulario para agregar un bloqueo
    public class BloqueoFormulario
    {
        [Required]
        public DateTime? Inicio { get; set; }

        [Required]
        public DateTime? Fin { get; set; }

        // Lo valida el repositorio, con su propio mensaje
        public string? Motivo { get; set; }

        // Solo el administrador (se valida en el controlador)
        public bool TodaLaClinica { get; set; }
    }

    // Pantalla DoctorADO/Bloqueos: el doctor, sus bloqueos (y los de la clínica) y el formulario
    public class BloqueosDoctorViewModel
    {
        public Doctor Doctor { get; set; } = new();
        public List<BloqueoDoctor> Bloqueos { get; set; } = new();
        public BloqueoFormulario Formulario { get; set; } = new();

        // Citas activas que caen en el bloqueo recién guardado (aviso; no se cancelan)
        public List<Cita> CitasAfectadas { get; set; } = new();
    }
}
