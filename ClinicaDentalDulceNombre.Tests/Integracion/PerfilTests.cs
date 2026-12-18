using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Tests.Autorizacion;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Perfil sin datos de demostración (tarea 1.2): estadísticas de las citas reales del usuario
    // de la sesión, hora real de inicio de sesión y nada de "Debug Info" ni console.log.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class PerfilTests : IDisposable
    {
        private readonly DatosPrueba _datos;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public PerfilTests(BaseDatosTemporalFixture bd)
        {
            _datos = new DatosPrueba(bd);
            if (BaseDatosTemporalFixture.MotivoOmision is null)
            {
                _fabrica = new FabricaAppBaseTemporal(bd.CadenaConexion);
                _cliente = _fabrica.CrearCliente();
            }
        }

        public void Dispose()
        {
            _cliente?.Dispose();
            _fabrica?.Dispose();
        }

        private async Task<(HttpStatusCode Codigo, string Html)> PerfilAsync(string rol, int id)
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Get, "/Perfil");
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, id.ToString());
            using var r = await _cliente!.SendAsync(peticion);
            return (r.StatusCode, WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
        }

        private static string Valor(string html, string atributo) =>
            Regex.Match(html, $"<[^>]*\\b{atributo}\\b[^>]*>\\s*([^<]*?)\\s*<").Groups[1].Value;

        private int AgregarCita(int idPaciente, int idDoctor, DateTime fecha, string estado) => _datos.Escalar(
            "INSERT INTO dbo.Citas (id_paciente, id_doctor, fecha_hora, motivo, estado) OUTPUT inserted.id_cita " +
            "VALUES (@p, @d, @f, 'Control', @e)",
            ("@p", idPaciente), ("@d", idDoctor), ("@f", fecha), ("@e", estado));

        // Paciente nuevo con un doctor nuevo: 1 completada, 2 programadas futuras, 1 programada
        // pasada y 1 cancelada. Devuelve los ids y la próxima cita.
        private (int Paciente, int Doctor, DateTime Proxima) CrearCitas()
        {
            var idPaciente = _datos.CrearPaciente();
            var idCita = _datos.CrearCita(idPaciente, new DateTime(2026, 11, 2, 9, 0, 0));
            var idDoctor = _datos.Escalar("SELECT id_doctor FROM dbo.Citas WHERE id_cita = @c", ("@c", idCita));
            var hoy = DateTime.Today;
            var proxima = hoy.AddDays(3).AddHours(9).AddMinutes(30);
            AgregarCita(idPaciente, idDoctor, proxima, "programada");
            AgregarCita(idPaciente, idDoctor, hoy.AddDays(20).AddHours(14), "programada");
            AgregarCita(idPaciente, idDoctor, hoy.AddDays(-5).AddHours(8), "programada");
            AgregarCita(idPaciente, idDoctor, hoy.AddDays(4).AddHours(8), "cancelada");
            return (idPaciente, idDoctor, proxima);
        }

        private static void SinDatosDeDemostracion(string html)
        {
            Assert.DoesNotContain("Debug Info", html);
            Assert.DoesNotContain("console.log", html);
            Assert.DoesNotContain("Calificación", html);
            Assert.DoesNotContain("+123 456 7890", html);
            Assert.DoesNotContain("usuario@ejemplo.com", html);
            Assert.DoesNotContain("email@ejemplo.com", html);
            Assert.DoesNotContain("Último acceso", html);
        }

        [HechoIntegracion]
        public async Task PerfilDelPaciente_MuestraLasEstadisticasDeSusCitas()
        {
            var (idPaciente, _, proxima) = CrearCitas();

            var (codigo, html) = await PerfilAsync(Roles.Paciente, idPaciente);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Equal("2", Valor(html, "data-citas-proximas"));
            Assert.Equal("1", Valor(html, "data-citas-completadas"));
            Assert.Equal(proxima.ToString("dd/MM/yyyy HH:mm"), Valor(html, "data-proxima-cita"));
            SinDatosDeDemostracion(html);
        }

        [HechoIntegracion]
        public async Task PerfilDelDoctor_MuestraLasEstadisticasDeLasCitasQueAtiende()
        {
            var (_, idDoctor, proxima) = CrearCitas();
            // Cita de otro paciente con el mismo doctor: también cuenta para él
            AgregarCita(_datos.CrearPaciente(), idDoctor, DateTime.Today.AddDays(-1).AddHours(10), "completada");

            var (codigo, html) = await PerfilAsync(Roles.Doctor, idDoctor);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Equal("2", Valor(html, "data-citas-proximas"));
            Assert.Equal("2", Valor(html, "data-citas-completadas"));
            Assert.Equal(proxima.ToString("dd/MM/yyyy HH:mm"), Valor(html, "data-proxima-cita"));
            SinDatosDeDemostracion(html);
        }

        [HechoIntegracion]
        public async Task PerfilSinCitas_MuestraCerosYSinProximaCita()
        {
            var (_, html) = await PerfilAsync(Roles.Paciente, _datos.CrearPaciente());

            Assert.Equal("0", Valor(html, "data-citas-proximas"));
            Assert.Equal("0", Valor(html, "data-citas-completadas"));
            Assert.Equal("—", Valor(html, "data-proxima-cita"));
        }

        [HechoIntegracion]
        public async Task Perfil_MuestraLaHoraRealDeInicioDeSesion()
        {
            var (_, html) = await PerfilAsync(Roles.Paciente, _datos.CrearPaciente());

            var esperado = HoraCostaRica.DesdeUtc(DateTime.Parse(FabricaAppPruebas.InicioSesion, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind)).ToString("dd/MM/yyyy HH:mm");
            Assert.Matches($"Sesión iniciada:</strong>\\s*{Regex.Escape(esperado)}", html);
        }

        [HechoIntegracion]
        public async Task PerfilDeOtroRol_NoMuestraEstadisticasDeCitas()
        {
            var (_, idDoctor, _) = CrearCitas();

            // Administrador: no tiene citas propias, aunque su id coincida con el de un doctor
            var (codigo, html) = await PerfilAsync(Roles.Administrador, idDoctor);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.DoesNotContain("data-citas-proximas", html);
            Assert.Contains("No hay estadísticas de citas para este usuario.", html);
        }
    }
}
