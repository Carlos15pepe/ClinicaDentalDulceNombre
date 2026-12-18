namespace ClinicaDentalDulceNombre.Models
{
    // Estadísticas reales del Perfil, calculadas con las citas del usuario de la sesión
    // (las del paciente o las del doctor). Sin acceso a datos para poder probarlas.
    public sealed class EstadisticasPerfil
    {
        // Citas en estado "programada" con fecha igual o posterior a ahora
        public int CitasProximas { get; init; }

        // Citas en estado "completada"
        public int CitasCompletadas { get; init; }

        // Fecha de la próxima cita programada; null si no tiene
        public DateTime? ProximaCita { get; init; }

        public static EstadisticasPerfil Calcular(IReadOnlyCollection<Cita> citas, DateTime ahora)
        {
            var proximas = citas
                .Where(c => EsEstado(c, "programada") && c.Fecha_hora >= ahora)
                .Select(c => c.Fecha_hora)
                .ToList();

            return new EstadisticasPerfil
            {
                CitasProximas = proximas.Count,
                CitasCompletadas = citas.Count(c => EsEstado(c, "completada")),
                ProximaCita = proximas.Count > 0 ? proximas.Min() : null
            };
        }

        private static bool EsEstado(Cita cita, string estado) =>
            string.Equals(cita.Estado?.Trim(), estado, StringComparison.OrdinalIgnoreCase);
    }
}
