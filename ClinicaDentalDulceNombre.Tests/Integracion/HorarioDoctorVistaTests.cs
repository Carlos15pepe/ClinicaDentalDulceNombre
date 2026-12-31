using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Pantalla DoctorADO/Horario con la app real sobre la base temporal: permisos por dueño,
    // mensajes en español, bitácora y enlace desde la lista de doctores.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class HorarioDoctorVistaTests : IDisposable
    {
        private const int IdAdministrador = 999999;

        private readonly DatosPrueba _datos;
        private readonly HorarioDoctorADORepository _repo;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public HorarioDoctorVistaTests(BaseDatosTemporalFixture bd)
        {
            _datos = new DatosPrueba(bd);
            _repo = new HorarioDoctorADORepository(_datos.Configuracion(), NullLogger<HorarioDoctorADORepository>.Instance);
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

        private record Respuesta(HttpStatusCode Codigo, string? Destino, string Html);

        private async Task<Respuesta> EnviarAsync(HttpMethod metodo, string ruta, string rol, int idUsuario,
            Dictionary<string, string>? formulario = null)
        {
            using var peticion = new HttpRequestMessage(metodo, ruta);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, idUsuario.ToString());
            if (formulario is not null) peticion.Content = new FormUrlEncodedContent(formulario);
            using var r = await _cliente!.SendAsync(peticion);
            var location = r.Headers.Location;
            var destino = location is null ? null : location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0];
            return new Respuesta(r.StatusCode, destino, WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
        }

        private Task<Respuesta> GetAsync(string ruta, string rol, int idUsuario) => EnviarAsync(HttpMethod.Get, ruta, rol, idUsuario);

        // POST con un token antiforgery válido del mismo usuario (el formulario de cerrar sesión está en
        // todas las páginas), para que un rechazo sea por permisos y no por falta de token
        private async Task<Respuesta> PostAsync(string ruta, string rol, int idUsuario, Dictionary<string, string> formulario)
        {
            var pagina = await GetAsync("/", rol, idUsuario);
            var token = Regex.Match(pagina.Html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            Assert.False(string.IsNullOrEmpty(token), "No se encontró el token antiforgery");
            return await EnviarAsync(HttpMethod.Post, ruta, rol, idUsuario, new(formulario) { ["__RequestVerificationToken"] = token });
        }

        private static Dictionary<string, string> Franja(string dia, string inicio, string fin) =>
            new() { ["Dia"] = dia, ["HoraInicio"] = inicio, ["HoraFin"] = fin };

        private Task<Respuesta> AgregarAsync(int doctor, string dia, string inicio, string fin, string rol = Roles.Doctor, int? idUsuario = null) =>
            PostAsync($"/DoctorADO/Horario/{doctor}", rol, idUsuario ?? doctor, Franja(dia, inicio, fin));

        private int CrearFranja(int doctor, DayOfWeek dia = DayOfWeek.Monday, int inicio = 8, int fin = 12)
        {
            Assert.Equal(ResultadoHorario.Ok, _repo.Guardar(new HorarioDoctor
            {
                Doctor_id = doctor, Dia_semana = dia,
                Hora_inicio = TimeSpan.FromHours(inicio), Hora_fin = TimeSpan.FromHours(fin)
            }, out var id));
            return id;
        }

        private int EnBitacora(string operacion, int idHorario) => _datos.Escalar(
            "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'HorariosDoctor' AND tipoOperacion = @o AND id_registro_afectado = @id",
            ("@o", operacion), ("@id", idHorario));

        // ---------- Pantalla ----------

        [HechoIntegracion]
        public async Task Get_AgrupaLasFranjasDeLunesADomingo()
        {
            int doctor = _datos.CrearDoctor("Dra. Ana Mora");
            CrearFranja(doctor, DayOfWeek.Sunday, 9, 11);
            CrearFranja(doctor, DayOfWeek.Monday, 13, 17);
            CrearFranja(doctor, DayOfWeek.Monday, 8, 12);

            var r = await GetAsync($"/DoctorADO/Horario/{doctor}", Roles.Doctor, doctor);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Dra. Ana Mora", r.Html);
            var dias = Regex.Matches(r.Html, "data-dia=\"(\\d)\"").Select(m => m.Groups[1].Value);
            Assert.Equal(new[] { "1", "2", "3", "4", "5", "6", "0" }, dias);
            Assert.Equal(5, Regex.Matches(r.Html, "Sin atención").Count);
            Assert.Matches("(?s)data-dia=\"1\".*08:00 a 12:00.*13:00 a 17:00.*data-dia=\"2\".*data-dia=\"0\".*09:00 a 11:00", r.Html);
            Assert.Contains("return confirm('¿Está seguro de que desea eliminar la franja del lunes de 08:00 a 12:00?')", r.Html);
        }

        // ---------- Agregar y eliminar ----------

        [TeoriaIntegracion]
        [InlineData(Roles.Doctor)]
        [InlineData(Roles.Administrador)]
        public async Task AgregarYEliminar_FuncionaYQuedaEnBitacora(string rol)
        {
            int doctor = _datos.CrearDoctor();
            int usuario = rol == Roles.Doctor ? doctor : IdAdministrador;

            var agregar = await AgregarAsync(doctor, "3", "08:00", "12:30", rol, usuario);
            Assert.Equal(HttpStatusCode.Redirect, agregar.Codigo);
            Assert.Equal($"/DoctorADO/Horario/{doctor}", agregar.Destino);
            var franja = Assert.Single(_repo.ListarPorDoctor(doctor));
            Assert.Equal((DayOfWeek.Wednesday, new TimeSpan(8, 0, 0), new TimeSpan(12, 30, 0)),
                (franja.Dia_semana, franja.Hora_inicio, franja.Hora_fin));
            Assert.Equal(1, EnBitacora("INSERT", franja.Horario_id));
            Assert.Contains("Franja agregada correctamente.", (await GetAsync(agregar.Destino!, rol, usuario)).Html);

            var eliminar = await PostAsync($"/DoctorADO/EliminarHorario/{doctor}", rol, usuario,
                new() { ["idHorario"] = franja.Horario_id.ToString() });
            Assert.Equal($"/DoctorADO/Horario/{doctor}", eliminar.Destino);
            Assert.Empty(_repo.ListarPorDoctor(doctor));
            Assert.Equal(1, EnBitacora("DELETE", franja.Horario_id));
            Assert.Contains("Franja eliminada correctamente.", (await GetAsync(eliminar.Destino!, rol, usuario)).Html);
        }

        // ---------- Permisos ----------

        [TeoriaIntegracion]
        [InlineData(Roles.Doctor, false)]
        [InlineData(Roles.Paciente, false)]
        [InlineData(Roles.Paciente, true)]  // paciente con el mismo número de id que el doctor
        public async Task OtroUsuario_NoPuedeVerAgregarNiEliminar(string rol, bool mismoId)
        {
            int doctor = _datos.CrearDoctor();
            int usuario = mismoId ? doctor : _datos.CrearDoctor();
            var franja = CrearFranja(doctor);

            var respuestas = new[]
            {
                await GetAsync($"/DoctorADO/Horario/{doctor}", rol, usuario),
                await AgregarAsync(doctor, "2", "08:00", "12:00", rol, usuario),
                await PostAsync($"/DoctorADO/EliminarHorario/{doctor}", rol, usuario, new() { ["idHorario"] = franja.ToString() })
            };

            Assert.All(respuestas, r => Assert.Equal("/Home/AccessDenied", r.Destino));
            Assert.Equal(franja, Assert.Single(_repo.ListarPorDoctor(doctor)).Horario_id);
        }

        [HechoIntegracion]
        public async Task Eliminar_FranjaDeOtroDoctorDesdeElHorarioPropio_NoLaBorra()
        {
            int doctor = _datos.CrearDoctor(), otro = _datos.CrearDoctor();
            var ajena = CrearFranja(otro);

            var r = await PostAsync($"/DoctorADO/EliminarHorario/{doctor}", Roles.Doctor, doctor, new() { ["idHorario"] = ajena.ToString() });

            Assert.Equal($"/DoctorADO/Horario/{doctor}", r.Destino);
            Assert.Contains("La franja de horario no existe.", (await GetAsync(r.Destino!, Roles.Doctor, doctor)).Html);
            Assert.Single(_repo.ListarPorDoctor(otro));
        }

        [HechoIntegracion]
        public async Task Post_SinTokenAntiforgery_SeRechaza()
        {
            int doctor = _datos.CrearDoctor();

            var r = await EnviarAsync(HttpMethod.Post, $"/DoctorADO/Horario/{doctor}", Roles.Doctor, doctor, Franja("1", "08:00", "12:00"));

            Assert.Equal(HttpStatusCode.BadRequest, r.Codigo);
            Assert.Empty(_repo.ListarPorDoctor(doctor));
        }

        [HechoIntegracion]
        public async Task ListaDeDoctores_SoloMuestraElEnlacePermitido()
        {
            int doctor = _datos.CrearDoctor(), otro = _datos.CrearDoctor();
            string propio = $"href=\"/DoctorADO/Horario/{doctor}\"", ajeno = $"href=\"/DoctorADO/Horario/{otro}\"";

            var comoDoctor = await GetAsync("/DoctorADO", Roles.Doctor, doctor);
            Assert.Contains(propio, comoDoctor.Html);
            Assert.DoesNotContain(ajeno, comoDoctor.Html);

            var comoAdministrador = await GetAsync("/DoctorADO", Roles.Administrador, IdAdministrador);
            Assert.Contains(propio, comoAdministrador.Html);
            Assert.Contains(ajeno, comoAdministrador.Html);
        }

        // ---------- Mensajes de error ----------

        [HechoIntegracion]
        public async Task Agregar_Traslape_MuestraElMensajeYConservaLoEscrito()
        {
            int doctor = _datos.CrearDoctor();
            CrearFranja(doctor);

            var r = await AgregarAsync(doctor, "1", "11:00", "15:00");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("La franja se traslapa con otra franja del doctor ese mismo día. Elija otras horas.", r.Html);
            Assert.Matches("<option value=\"1\" selected=\"selected\">Lunes", r.Html);
            Assert.Matches("(?s)name=\"HoraInicio\"[^>]*value=\"11:00\"", r.Html);
            Assert.Matches("(?s)name=\"HoraFin\"[^>]*value=\"15:00\"", r.Html);
            Assert.Single(_repo.ListarPorDoctor(doctor));
        }

        [TeoriaIntegracion]
        [InlineData("1", "12:00", "08:00")]  // fin antes del inicio
        [InlineData("1", "08:00", "08:00")]
        [InlineData("1", "", "12:00")]
        [InlineData("1", "08:00", "24:00")]  // no es una hora del día
        [InlineData("1", "abc", "12:00")]
        [InlineData("", "08:00", "12:00")]
        [InlineData("9", "08:00", "12:00")]
        public async Task Agregar_DiaUHorasInvalidos_MuestraUnSoloMensajeEnEspanol(string dia, string inicio, string fin)
        {
            int doctor = _datos.CrearDoctor();

            var r = await AgregarAsync(doctor, dia, inicio, fin);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Single(Regex.Matches(r.Html, "Seleccione un día válido y una hora de fin posterior a la hora de inicio\\."));
            Assert.DoesNotMatch("The value|is required|is not valid", r.Html);
            Assert.Empty(_repo.ListarPorDoctor(doctor));
        }

        [TeoriaIntegracion]
        [InlineData(true)]
        [InlineData(false)]
        public async Task DoctorInexistente_VuelveALaListaConElMensaje(bool agregar)
        {
            const int inexistente = int.MaxValue;
            var r = agregar
                ? await AgregarAsync(inexistente, "1", "08:00", "12:00", Roles.Administrador, IdAdministrador)
                : await GetAsync($"/DoctorADO/Horario/{inexistente}", Roles.Administrador, IdAdministrador);

            Assert.Equal("/DoctorADO", r.Destino);
            Assert.Contains("El doctor seleccionado no existe o no está activo.",
                (await GetAsync("/DoctorADO", Roles.Administrador, IdAdministrador)).Html);
        }

        [HechoIntegracion]
        public async Task Agregar_DoctorInactivo_MuestraElMensaje()
        {
            int doctor = _datos.CrearDoctor();
            _datos.Escalar("UPDATE dbo.Doctores SET activo = 0 WHERE id_doctor = @d; SELECT @@ROWCOUNT", ("@d", doctor));

            var r = await AgregarAsync(doctor, "1", "08:00", "12:00", Roles.Administrador, IdAdministrador);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("El doctor seleccionado no existe o no está activo.", r.Html);
        }
    }
}
