using System.Security.Claims;

namespace ClinicaDentalDulceNombre.Helpers
{
    // Nombres de los roles que se emiten como ClaimTypes.Role al iniciar sesión.
    // Usar estas constantes en [Authorize(Roles = ...)] y en User.IsInRole(...)
    // para no repetir cadenas sueltas.
    public static class Roles
    {
        public const string Administrador = "Administrador";
        public const string Doctor = "Doctor";
        public const string Paciente = "Paciente";

        // Personal de la clínica: puede entrar a las pantallas de administración.
        // Hoy el login solo emite "Doctor" y "Paciente"; "Administrador" se incluye
        // para cuando ese rol exista.
        public const string Personal = Doctor + "," + Administrador;

        // Horario y bloqueos de un doctor: solo el administrador y el propio doctor (no los demás doctores).
        // El id solo cuenta con rol Doctor: el id de un paciente puede coincidir con el de un doctor.
        public static bool PuedeGestionarHorario(this ClaimsPrincipal usuario, int idDoctor) =>
            usuario.IsInRole(Administrador)
            || (usuario.IsInRole(Doctor) && usuario.FindFirstValue(ClaimTypes.NameIdentifier) == idDoctor.ToString());
    }
}
