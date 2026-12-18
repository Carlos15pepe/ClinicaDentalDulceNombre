using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Tests.Integracion;

namespace ClinicaDentalDulceNombre.Tests
{
    // Tarea 1.4: la app usa la hora de Costa Rica (UTC-6, sin horario de verano) sin depender
    // de la zona horaria del servidor.
    public class HoraCostaRicaTests
    {
        private static string RaizProyecto => Path.GetDirectoryName(BaseDatosTemporalFixture.RutaDatabase)!;

        [Theory]
        [InlineData("2026-12-17T15:30:00Z", "2026-12-17 09:30")]
        [InlineData("2026-06-15T12:00:00Z", "2026-06-15 06:00")]  // junio: Costa Rica no adelanta la hora
        [InlineData("2026-12-18T03:15:00Z", "2026-12-17 21:15")]  // en UTC ya es el día siguiente
        public void DesdeUtc_RestaSeisHorasTodoElAño(string utc, string esperado)
        {
            var instante = DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

            var cr = HoraCostaRica.DesdeUtc(instante);

            Assert.Equal(esperado, cr.ToString("yyyy-MM-dd HH:mm"));
            Assert.Equal(DateTimeKind.Unspecified, cr.Kind);
        }

        [Fact]
        public void DesdeUtc_ConHoraLocalDelServidor_UsaElMismoInstante()
        {
            var utc = new DateTime(2026, 12, 17, 15, 30, 0, DateTimeKind.Utc);

            Assert.Equal(HoraCostaRica.DesdeUtc(utc), HoraCostaRica.DesdeUtc(utc.ToLocalTime()));
        }

        [Fact]
        public void Ahora_EsUtcMenosSeisHoras_YHoyEsSuFecha()
        {
            var esperado = DateTime.UtcNow.AddHours(-6);

            var ahora = HoraCostaRica.Ahora;

            Assert.InRange((ahora - esperado).Duration(), TimeSpan.Zero, TimeSpan.FromMinutes(1));
            Assert.Equal(HoraCostaRica.Ahora.Date, HoraCostaRica.Hoy);
            Assert.Equal(TimeSpan.FromHours(-6), HoraCostaRica.Zona.GetUtcOffset(DateTime.UtcNow));
        }

        // Ningún archivo de la app usa la hora del servidor: DateTime.Now / DateTime.Today en C# y
        // Razor, ni GETDATE() en el SQL escrito en C#. Solo HoraCostaRica la calcula (desde UtcNow).
        public static IEnumerable<object[]> UsosDeLaHoraDelServidor()
        {
            // Distingue mayúsculas: getDate() de JavaScript (fecha del navegador del usuario) es válido
            var patron = new Regex(@"\bDateTime\.(Now|Today)\b|\bGETDATE\s*\(");
            var carpetas = new[] { "Controllers", "Data", "Helpers", "Models", "Services", "Views" };
            return carpetas
                .SelectMany(c => Directory.EnumerateFiles(Path.Combine(RaizProyecto, c), "*.*", SearchOption.AllDirectories))
                .Append(Path.Combine(RaizProyecto, "Program.cs"))
                .Where(a => a.EndsWith(".cs") || a.EndsWith(".cshtml"))
                // AuthRepository no está en uso (no está registrado en DI); se borra en la tarea 2.12
                .Where(a => Path.GetFileName(a) is not ("HoraCostaRica.cs" or "AuthRepository.cs"))
                .SelectMany(a => File.ReadLines(a)
                    .Select((linea, i) => (linea, i))
                    .Where(x => patron.IsMatch(x.linea) && !x.linea.TrimStart().StartsWith("//"))
                    .Select(x => new object[] { $"{Path.GetRelativePath(RaizProyecto, a).Replace('\\', '/')}:{x.i + 1}", x.linea.Trim() }))
                .DefaultIfEmpty(new object[] { "(ninguno)", "" });
        }

        [Theory]
        [MemberData(nameof(UsosDeLaHoraDelServidor))]
        public void App_NoUsaLaHoraDelServidor(string ubicacion, string linea)
        {
            Assert.True(ubicacion == "(ninguno)", $"{ubicacion}: {linea} (usar HoraCostaRica o dbo.fn_ahora_costa_rica())");
        }
    }
}
