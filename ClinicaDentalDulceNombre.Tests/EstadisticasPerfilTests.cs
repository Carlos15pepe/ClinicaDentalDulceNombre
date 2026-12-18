using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Tests
{
    // Estadísticas del Perfil (tarea 1.2): salen de las citas reales, no de números fijos.
    public class EstadisticasPerfilTests
    {
        private static readonly DateTime Ahora = new(2026, 12, 17, 10, 0, 0);

        private static Cita Cita(string? estado, DateTime fecha) => new() { Estado = estado, Fecha_hora = fecha };

        [Fact]
        public void SinCitas_TodoEnCeroYSinProximaCita()
        {
            var e = EstadisticasPerfil.Calcular(new List<Cita>(), Ahora);

            Assert.Equal(0, e.CitasProximas);
            Assert.Equal(0, e.CitasCompletadas);
            Assert.Null(e.ProximaCita);
        }

        [Fact]
        public void CuentaProgramadasFuturasYCompletadas_IgnoraCanceladasYProgramadasPasadas()
        {
            var citas = new List<Cita>
            {
                Cita("programada", Ahora.AddDays(3)),
                Cita("programada", Ahora.AddHours(1)),
                Cita("programada", Ahora.AddDays(-2)),  // pasada sin marcar: no es próxima
                Cita("cancelada", Ahora.AddDays(1)),
                Cita("completada", Ahora.AddDays(-10)),
                Cita("completada", Ahora.AddDays(-30)),
                Cita(null, Ahora.AddDays(5))
            };

            var e = EstadisticasPerfil.Calcular(citas, Ahora);

            Assert.Equal(2, e.CitasProximas);
            Assert.Equal(2, e.CitasCompletadas);
            Assert.Equal(Ahora.AddHours(1), e.ProximaCita);
        }

        [Fact]
        public void EstadoSinImportarMayusculasNiEspacios()
        {
            var citas = new List<Cita> { Cita(" Programada ", Ahora), Cita("COMPLETADA", Ahora.AddDays(-1)) };

            var e = EstadisticasPerfil.Calcular(citas, Ahora);

            Assert.Equal(1, e.CitasProximas);
            Assert.Equal(1, e.CitasCompletadas);
            Assert.Equal(Ahora, e.ProximaCita);
        }
    }
}
