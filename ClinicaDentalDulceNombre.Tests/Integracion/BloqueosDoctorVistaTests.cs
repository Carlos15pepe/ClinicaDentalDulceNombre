using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Pantalla DoctorADO/Bloqueos con la app real sobre la base temporal: permisos (los bloqueos de
    // toda la clínica son solo del administrador), mensajes en español, bitácora y enlace.
    // Los bloqueos de la clínica los ven todos los doctores: cada prueba usa un año distinto (2040-2049).
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class BloqueosDoctorVistaTests : IDisposable
    {
        private const int IdAdministrador = 999999;

        private readonly DatosPrueba _datos;
        private readonly BloqueoDoctorADORepository _repo;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public BloqueosDoctorVistaTests(BaseDatosTemporalFixture bd)
        {
            _datos = new DatosPrueba(bd);
            _repo = new BloqueoDoctorADORepository(_datos.Configuracion(), NullLogger<BloqueoDoctorADORepository>.Instance);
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

        private static Dictionary<string, string> Bloqueo(string inicio, string fin, string motivo, bool clinica = false)
        {
            var datos = new Dictionary<string, string> { ["Inicio"] = inicio, ["Fin"] = fin, ["Motivo"] = motivo };
            if (clinica) datos["TodaLaClinica"] = "true";
            return datos;
        }

        private Task<Respuesta> EliminarAsync(int doctor, int bloqueo, string rol, int idUsuario) =>
            PostAsync($"/DoctorADO/EliminarBloqueo/{doctor}", rol, idUsuario, new() { ["idBloqueo"] = bloqueo.ToString() });

        private int Crear(int? doctor, DateTime inicio, DateTime fin, string motivo = "Vacaciones")
        {
            Assert.Equal(ResultadoBloqueo.Ok, _repo.Guardar(
                new BloqueoDoctor { Doctor_id = doctor, Fecha_hora_inicio = inicio, Fecha_hora_fin = fin, Motivo = motivo }, out var id));
            return id;
        }

        private int EnBitacora(string operacion, int id) => _datos.Escalar(
            "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'BloqueosDoctor' AND tipoOperacion = @o AND id_registro_afectado = @id",
            ("@o", operacion), ("@id", id));

        private List<BloqueoDoctor> Propios(int doctor) => _repo.ListarPorDoctor(doctor).Where(b => b.Doctor_id == doctor).ToList();

        private static string Fila(Respuesta r, int bloqueo) =>
            Regex.Match(r.Html, $"(?s)<tr data-bloqueo=\"{bloqueo}\">.*?</tr>").Value;

        // ---------- Bloqueos del doctor ----------

        [TeoriaIntegracion]
        [InlineData(Roles.Doctor)]
        [InlineData(Roles.Administrador)]
        public async Task AgregarYEliminar_DelDoctor_FuncionaYQuedaEnBitacora(string rol)
        {
            int doctor = _datos.CrearDoctor();
            int usuario = rol == Roles.Doctor ? doctor : IdAdministrador;

            var agregar = await PostAsync($"/DoctorADO/Bloqueos/{doctor}", rol, usuario,
                Bloqueo("2035-03-05T08:00", "2035-03-09T17:30", "Capacitación"));
            Assert.Equal($"/DoctorADO/Bloqueos/{doctor}", agregar.Destino);
            var bloqueo = Assert.Single(Propios(doctor));
            Assert.Equal((new DateTime(2035, 3, 5, 8, 0, 0), new DateTime(2035, 3, 9, 17, 30, 0), "Capacitación"),
                (bloqueo.Fecha_hora_inicio, bloqueo.Fecha_hora_fin, bloqueo.Motivo));
            Assert.Equal(1, EnBitacora("INSERT", bloqueo.Bloqueo_id));

            var pagina = await GetAsync(agregar.Destino!, rol, usuario);
            Assert.Contains("Bloqueo agregado correctamente.", pagina.Html);
            var fila = Fila(pagina, bloqueo.Bloqueo_id);
            Assert.Contains("<td>05/03/2035 08:00</td>", fila);
            Assert.Contains("<td>09/03/2035 17:30</td>", fila);
            Assert.Contains("return confirm('¿Está seguro de que desea eliminar el bloqueo del 05/03/2035 08:00 al 09/03/2035 17:30?')", fila);

            var eliminar = await EliminarAsync(doctor, bloqueo.Bloqueo_id, rol, usuario);
            Assert.Equal($"/DoctorADO/Bloqueos/{doctor}", eliminar.Destino);
            Assert.Empty(Propios(doctor));
            Assert.Equal(1, EnBitacora("DELETE", bloqueo.Bloqueo_id));
            Assert.Contains("Bloqueo eliminado correctamente.", (await GetAsync(eliminar.Destino!, rol, usuario)).Html);
        }

        [TeoriaIntegracion]
        [InlineData(Roles.Doctor, false)]
        [InlineData(Roles.Paciente, false)]
        [InlineData(Roles.Paciente, true)]  // paciente con el mismo número de id que el doctor
        public async Task OtroUsuario_NoPuedeVerAgregarNiEliminar(string rol, bool mismoId)
        {
            int doctor = _datos.CrearDoctor();
            int usuario = mismoId ? doctor : _datos.CrearDoctor();
            var bloqueo = Crear(doctor, new(2035, 1, 1), new(2035, 1, 2));

            var respuestas = new[]
            {
                await GetAsync($"/DoctorADO/Bloqueos/{doctor}", rol, usuario),
                await PostAsync($"/DoctorADO/Bloqueos/{doctor}", rol, usuario, Bloqueo("2035-02-01T00:00", "2035-02-02T00:00", "x")),
                await EliminarAsync(doctor, bloqueo, rol, usuario)
            };

            Assert.All(respuestas, r => Assert.Equal("/Home/AccessDenied", r.Destino));
            Assert.Equal(bloqueo, Assert.Single(Propios(doctor)).Bloqueo_id);
        }

        [HechoIntegracion]
        public async Task Eliminar_BloqueoDeOtroDoctorDesdeLaPantallaPropia_NoLoBorra()
        {
            int doctor = _datos.CrearDoctor(), otro = _datos.CrearDoctor();
            var ajeno = Crear(otro, new(2035, 1, 1), new(2035, 1, 2));

            var r = await EliminarAsync(doctor, ajeno, Roles.Doctor, doctor);

            Assert.Contains("El bloqueo no existe.", (await GetAsync(r.Destino!, Roles.Doctor, doctor)).Html);
            Assert.Single(Propios(otro));
        }

        // ---------- Bloqueos de toda la clínica ----------

        [HechoIntegracion]
        public async Task DeLaClinica_ElAdministradorLoCreaYLoElimina()
        {
            int doctor = _datos.CrearDoctor();

            var agregar = await PostAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Administrador, IdAdministrador,
                Bloqueo("2040-09-15T00:00", "2040-09-16T00:00", "Feriado 2040", clinica: true));
            var bloqueo = Assert.Single(_repo.ListarPorDoctor(doctor), b => b.Motivo == "Feriado 2040");
            Assert.Null(bloqueo.Doctor_id);
            Assert.Equal(1, EnBitacora("INSERT", bloqueo.Bloqueo_id));

            var pagina = await GetAsync(agregar.Destino!, Roles.Administrador, IdAdministrador);
            Assert.Contains("Bloqueo de toda la clínica agregado correctamente.", pagina.Html);
            Assert.Contains("name=\"TodaLaClinica\"", pagina.Html);
            Assert.Contains("Eliminar", Fila(pagina, bloqueo.Bloqueo_id));

            await EliminarAsync(doctor, bloqueo.Bloqueo_id, Roles.Administrador, IdAdministrador);
            Assert.DoesNotContain(_repo.ListarPorDoctor(doctor), b => b.Bloqueo_id == bloqueo.Bloqueo_id);
            Assert.Equal(1, EnBitacora("DELETE", bloqueo.Bloqueo_id));
        }

        [HechoIntegracion]
        public async Task DeLaClinica_ElDoctorLoVePeroNoLoCreaNiLoElimina()
        {
            int doctor = _datos.CrearDoctor();
            var feriado = Crear(null, new(2041, 9, 15), new(2041, 9, 16), "Feriado 2041");

            var pagina = await GetAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Doctor, doctor);
            var fila = Fila(pagina, feriado);
            Assert.Contains("Feriado 2041", fila);
            Assert.Contains("Toda la clínica", fila);
            Assert.DoesNotContain("Eliminar", fila);
            Assert.DoesNotContain("name=\"TodaLaClinica\"", pagina.Html);

            // Aunque altere el formulario
            var eliminar = await EliminarAsync(doctor, feriado, Roles.Doctor, doctor);
            var crear = await PostAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Doctor, doctor,
                Bloqueo("2041-12-25T00:00", "2041-12-26T00:00", "Falso feriado", clinica: true));

            Assert.Equal("/Home/AccessDenied", eliminar.Destino);
            Assert.Equal("/Home/AccessDenied", crear.Destino);
            var lista = _repo.ListarPorDoctor(doctor);
            Assert.Contains(lista, b => b.Bloqueo_id == feriado);
            Assert.DoesNotContain(lista, b => b.Motivo == "Falso feriado");
        }

        // ---------- Mensajes de error ----------

        [HechoIntegracion]
        public async Task Agregar_Traslape_MuestraElMensajeYConservaLoEscrito()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, new(2035, 5, 1), new(2035, 5, 10));

            var r = await PostAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Doctor, doctor,
                Bloqueo("2035-05-09T08:00", "2035-05-12T17:00", "Congreso"));

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("El bloqueo se traslapa con otro bloqueo del doctor. Elija otras fechas.", r.Html);
            Assert.Contains("value=\"2035-05-09T08:00\"", r.Html);
            Assert.Contains("value=\"2035-05-12T17:00\"", r.Html);
            Assert.Contains("value=\"Congreso\"", r.Html);
            Assert.Single(Propios(doctor));
        }

        [HechoIntegracion]
        public async Task Agregar_TraslapeDeLaClinica_LoDiceEnElMensaje()
        {
            Crear(null, new(2042, 9, 15), new(2042, 9, 16), "Feriado 2042");

            var r = await PostAsync($"/DoctorADO/Bloqueos/{_datos.CrearDoctor()}", Roles.Administrador, IdAdministrador,
                Bloqueo("2042-09-15T00:00", "2042-09-16T00:00", "Repetido", clinica: true));

            Assert.Contains("El bloqueo se traslapa con otro bloqueo de toda la clínica. Elija otras fechas.", r.Html);
        }

        [TeoriaIntegracion]
        [InlineData("2035-05-02T08:00", "2035-05-01T08:00", "Vacaciones", "Indique la fecha y hora de inicio")]
        [InlineData("2035-05-01T08:00", "2035-05-01T08:00", "Vacaciones", "Indique la fecha y hora de inicio")]
        [InlineData("", "2035-05-01T08:00", "Vacaciones", "Indique la fecha y hora de inicio")]
        [InlineData("abc", "2035-05-01T08:00", "Vacaciones", "Indique la fecha y hora de inicio")]
        [InlineData("0001-01-01T00:00", "2035-05-01T08:00", "Vacaciones", "Indique la fecha y hora de inicio")]
        [InlineData("2035-05-01T08:00", "2035-05-02T08:00", "", "Escriba el motivo del bloqueo")]
        [InlineData("2035-05-01T08:00", "2035-05-02T08:00", "   ", "Escriba el motivo del bloqueo")]
        public async Task Agregar_DatosInvalidos_MuestraElMensajeEnEspanol(string inicio, string fin, string motivo, string mensaje)
        {
            int doctor = _datos.CrearDoctor();

            var r = await PostAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Doctor, doctor, Bloqueo(inicio, fin, motivo));

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Single(Regex.Matches(r.Html, mensaje));
            Assert.DoesNotMatch("The value|is required|is not valid", r.Html);
            Assert.Empty(Propios(doctor));
        }

        [HechoIntegracion]
        public async Task DoctorInexistente_VuelveALaListaConElMensaje_YElInactivoLoVeEnElFormulario()
        {
            const string mensaje = "El doctor seleccionado no existe o no está activo.";
            var datos = Bloqueo("2035-05-01T08:00", "2035-05-02T08:00", "Vacaciones");

            var inexistente = await PostAsync($"/DoctorADO/Bloqueos/{int.MaxValue}", Roles.Administrador, IdAdministrador, datos);
            Assert.Equal("/DoctorADO", inexistente.Destino);
            Assert.Contains(mensaje, (await GetAsync("/DoctorADO", Roles.Administrador, IdAdministrador)).Html);

            int inactivo = _datos.CrearDoctor();
            _datos.Escalar("UPDATE dbo.Doctores SET activo = 0 WHERE id_doctor = @d; SELECT @@ROWCOUNT", ("@d", inactivo));
            Assert.Contains(mensaje, (await PostAsync($"/DoctorADO/Bloqueos/{inactivo}", Roles.Administrador, IdAdministrador, datos)).Html);
        }

        // ---------- Otros ----------

        [HechoIntegracion]
        public async Task Motivo_SeMuestraEscapado()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, new(2035, 1, 1), new(2035, 1, 2), "<script>alert(1)</script>");

            using var peticion = new HttpRequestMessage(HttpMethod.Get, $"/DoctorADO/Bloqueos/{doctor}");
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, Roles.Doctor);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, doctor.ToString());
            using var respuesta = await _cliente!.SendAsync(peticion);

            var crudo = await respuesta.Content.ReadAsStringAsync();
            Assert.DoesNotContain("<script>alert(1)</script>", crudo);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", crudo);
        }

        [HechoIntegracion]
        public async Task ListaDeDoctores_SoloMuestraElEnlacePermitido()
        {
            int doctor = _datos.CrearDoctor(), otro = _datos.CrearDoctor();

            var html = (await GetAsync("/DoctorADO", Roles.Doctor, doctor)).Html;

            Assert.Contains($"href=\"/DoctorADO/Bloqueos/{doctor}\"", html);
            Assert.DoesNotContain($"href=\"/DoctorADO/Bloqueos/{otro}\"", html);
        }
    }
}
