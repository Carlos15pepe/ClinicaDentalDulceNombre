namespace ClinicaDentalDulceNombre.Helpers
{
    // Hora de Costa Rica (America/Costa_Rica, UTC-6 sin horario de verano) sin depender de la
    // zona horaria del servidor: en Azure o Linux el servidor suele estar en UTC.
    // Usar siempre HoraCostaRica.Ahora / Hoy en lugar de DateTime.Now / DateTime.Today.
    // En SQL el equivalente es dbo.fn_ahora_costa_rica() (migración 006), nunca GETDATE().
    // Las fechas se guardan en la base como hora de Costa Rica (DATETIME sin zona).
    public static class HoraCostaRica
    {
        public static readonly TimeZoneInfo Zona = BuscarZona();

        // Fecha y hora actual de Costa Rica (Kind = Unspecified, como las que vienen de la base)
        public static DateTime Ahora => DesdeUtc(DateTime.UtcNow);

        // Fecha de hoy en Costa Rica, a las 00:00
        public static DateTime Hoy => Ahora.Date;

        // Convierte un instante UTC (o local del servidor, si Kind = Local) a hora de Costa Rica
        public static DateTime DesdeUtc(DateTime instante)
        {
            var utc = instante.Kind switch
            {
                DateTimeKind.Utc => instante,
                DateTimeKind.Local => instante.ToUniversalTime(),
                _ => DateTime.SpecifyKind(instante, DateTimeKind.Utc)
            };
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utc, Zona), DateTimeKind.Unspecified);
        }

        // IANA (Linux, y Windows con ICU desde .NET 6), luego el nombre de Windows. Si ninguno
        // existe, UTC-6 fijo: Costa Rica no usa horario de verano desde 1992.
        private static TimeZoneInfo BuscarZona()
        {
            foreach (var id in new[] { "America/Costa_Rica", "Central America Standard Time" })
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return TimeZoneInfo.CreateCustomTimeZone("America/Costa_Rica", TimeSpan.FromHours(-6), "Costa Rica", "Costa Rica");
        }
    }
}
