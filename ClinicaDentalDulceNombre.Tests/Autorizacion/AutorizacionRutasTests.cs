using System.Net;
using ClinicaDentalDulceNombre.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClinicaDentalDulceNombre.Tests.Autorizacion
{
    // Matriz de autorización: cada ruta se prueba sin sesión, como Paciente, como Doctor
    // y como Administrador, y se compara con el resultado esperado.
    // Al agregar un controlador o una acción, agregar sus rutas al grupo que corresponda.
    public class AutorizacionRutasTests : IClassFixture<FabricaAppPruebas>
    {
        public enum Resultado
        {
            Permitido, // pasó la autorización y llegó a la acción (200, 400 antiforgery, 500 sin BD, redirección propia)
            Login,     // 302 a /Auth/Login?ReturnUrl=...
            Denegado,  // 302 a /Home/AccessDenied
            NoExiste   // 404: la acción fue eliminada
        }

        private const string Anonimo = "Anonimo";
        private static readonly string[] Perfiles = { Anonimo, Roles.Paciente, Roles.Doctor, Roles.Administrador };

        // Públicas: cualquiera, con o sin sesión
        private static readonly string[] RutasPublicas =
        {
            "GET /", "GET /Home/Index", "GET /Home/Privacy", "GET /Home/DescargarManual", "GET /Home/Error",
            "GET /Auth/Login", "POST /Auth/Login",
            "GET /Auth/Register", "POST /Auth/Register",
            "GET /Auth/ForgotPassword", "POST /Auth/ForgotPassword",
            "GET /Auth/ResetPassword?token=abc&email=a@b.com", "POST /Auth/ResetPassword",
            "GET /AyudaADO", "GET /AyudaADO/FAQ", "POST /AyudaADO/BuscarFAQ",
            "GET /AyudaADO/Contacto", "POST /AyudaADO/Contacto",
            "GET /VersionADO",
            "GET /css/site.css", "GET /js/cedula-mask.js", "GET /css/odontograma.css", "GET /js/odontograma.js",
            "GET /images/logo.jpg" // logo del encabezado y del menú lateral
        };

        // Requieren sesión, pero cualquier rol puede entrar
        // (CitaADO filtra por rol dentro de cada acción)
        private static readonly string[] RutasConSesion =
        {
            "POST /Auth/Logout",
            "GET /VersionADO/Historial", "GET /VersionADO/Detalles/1", "GET /VersionADO/Reporte",
            "GET /VersionADO/Reportes", "GET /VersionADO/GenerarReporteCompleto", "GET /VersionADO/GenerarReporteActual",
            "GET /Perfil",
            "GET /CitaADO", "GET /CitaADO?vista=miscitas", "GET /CitaADO/Create", "POST /CitaADO/Create",
            "GET /CitaADO/Edit/1", "POST /CitaADO/Cancelar/1", "POST /CitaADO/CambiarEstado/1",
            "GET /CitaADO/Reportes", "GET /CitaADO/GenerarReporteCompleto",
            "POST /CitaADO/GenerarReportePorFechas", "POST /CitaADO/GenerarReportePorEstado",
            "GET /OdontogramaADO/Ver/1" // un Paciente solo ve los suyos (se prueba con la base temporal)
        };

        // Solo personal de la clínica: [Authorize(Roles = Roles.Personal)]
        private static readonly string[] RutasPersonal =
        {
            "GET /Citas", "GET /Citas/Create", "POST /Citas/Create", "GET /Citas/Edit/1", "POST /Citas/Edit/1",
            "POST /Citas/CambiarEstado/1", "GET /Citas/Reportes",
            "GET /PacienteADO", "GET /PacienteADO/Create", "POST /PacienteADO/Create",
            "GET /PacienteADO/Edit/1", "POST /PacienteADO/Edit/1", "GET /PacienteADO/Details/1",
            "GET /DoctorADO", "GET /DoctorADO/Create", "POST /DoctorADO/Create",
            "GET /DoctorADO/Edit/1", "POST /DoctorADO/Edit/1",
            // Horario y bloqueos: el Doctor de prueba tiene id 1, así que es el suyo (el de otro: DatosDeOtroDoctor_...)
            "GET /DoctorADO/Horario/1", "POST /DoctorADO/Horario/1", "POST /DoctorADO/EliminarHorario/1",
            "GET /DoctorADO/Bloqueos/1", "POST /DoctorADO/Bloqueos/1", "POST /DoctorADO/EliminarBloqueo/1",
            "GET /RolADO", "GET /RolADO/Create", "POST /RolADO/Create", "GET /RolADO/Edit/1", "POST /RolADO/Edit/1",
            "GET /TratamientoADO", "GET /TratamientoADO/Create", "POST /TratamientoADO/Create",
            "GET /TratamientoADO/Edit/1", "POST /TratamientoADO/Edit/1",
            "GET /DiagnosticoADO", "GET /DiagnosticoADO/Details/1", "GET /DiagnosticoADO/Create",
            "POST /DiagnosticoADO/Create", "GET /DiagnosticoADO/Edit/1", "POST /DiagnosticoADO/Edit/1",
            "GET /DiagnosticoADO/Reportes", "GET /DiagnosticoADO/GenerarReporteCompleto",
            "POST /DiagnosticoADO/GenerarReportePorFechas", "POST /DiagnosticoADO/GenerarReportePorPaciente",
            "POST /DiagnosticoADO/VerificarDiagnosticoExistente",
            "GET /BitacoraADO", "POST /BitacoraADO/Filtrar", "GET /BitacoraADO/Reportes",
            "GET /BitacoraADO/GenerarReporteCompleto", "POST /BitacoraADO/GenerarReportePorFechas",
            "GET /BitacoraADO/LimpiarFiltros",
            "GET /OdontogramaADO/Historial/1", "GET /OdontogramaADO/Editar/1", "POST /OdontogramaADO/Editar/1"
        };

        // Solo pacientes: [Authorize(Roles = Roles.Paciente)]; el personal recibe Acceso denegado
        private static readonly string[] RutasSoloPaciente =
        {
            "GET /OdontogramaADO/MisOdontogramas"
        };

        // Acciones eliminadas: sin sesión la política global manda al login; con sesión, 404
        private static readonly string[] RutasEliminadas =
        {
            "GET /debug-user-info", "GET /Perfil/Editar", "GET /Perfil/CambiarPassword",
            // Imagen del diagnóstico (función quitada): antes wwwroot la servía a cualquiera, sin sesión
            "GET /images/diagnosticos/091cc1b7-2d1d-4b7d-93f3-8ebcea0c4c68.jpeg"
        };

        public static IEnumerable<object[]> Matriz()
        {
            foreach (var ruta in RutasPublicas)
                foreach (var perfil in Perfiles)
                    yield return new object[] { ruta, perfil, Resultado.Permitido };

            foreach (var ruta in RutasConSesion)
                foreach (var perfil in Perfiles)
                    yield return new object[] { ruta, perfil, perfil == Anonimo ? Resultado.Login : Resultado.Permitido };

            foreach (var ruta in RutasPersonal)
                foreach (var perfil in Perfiles)
                    yield return new object[]
                    {
                        ruta, perfil,
                        perfil == Anonimo ? Resultado.Login
                        : perfil == Roles.Paciente ? Resultado.Denegado
                        : Resultado.Permitido
                    };

            foreach (var ruta in RutasSoloPaciente)
                foreach (var perfil in Perfiles)
                    yield return new object[]
                    {
                        ruta, perfil,
                        perfil == Anonimo ? Resultado.Login
                        : perfil == Roles.Paciente ? Resultado.Permitido
                        : Resultado.Denegado
                    };

            foreach (var ruta in RutasEliminadas)
                foreach (var perfil in Perfiles)
                    yield return new object[] { ruta, perfil, perfil == Anonimo ? Resultado.Login : Resultado.NoExiste };
        }

        private readonly FabricaAppPruebas _fabrica;
        private readonly HttpClient _cliente;

        public AutorizacionRutasTests(FabricaAppPruebas fabrica)
        {
            _fabrica = fabrica;
            _cliente = fabrica.CrearCliente();
        }

        [Theory]
        [MemberData(nameof(Matriz))]
        public async Task Ruta_DevuelveElResultadoEsperadoSegunPerfil(string ruta, string perfil, Resultado esperado)
        {
            var respuesta = await EnviarAsync(ruta, perfil);

            Assert.True(Clasificar(respuesta) == esperado,
                $"{ruta} como {perfil}: se esperaba {esperado}, se obtuvo {Describir(respuesta)}");
        }

        [Theory]
        [InlineData(Anonimo, Resultado.Login)]
        [InlineData(Roles.Paciente, Resultado.Denegado)]
        [InlineData(Roles.Doctor, Resultado.Denegado)]
        [InlineData(Roles.Administrador, Resultado.Permitido)]
        public async Task DatosDeOtroDoctor_SoloEntraElAdministrador(string perfil, Resultado esperado)
        {
            foreach (var pantalla in new[] { "Horario", "Bloqueos" })
            {
                var respuesta = await EnviarAsync($"GET /DoctorADO/{pantalla}/2", perfil); // el usuario de prueba es el 1
                Assert.True(Clasificar(respuesta) == esperado, $"{pantalla} como {perfil}: se obtuvo {Describir(respuesta)}");
            }
        }

        [Fact]
        public void LasPruebasNoUsanLaBaseDeDatosReal()
        {
            var config = _fabrica.Services.GetRequiredService<IConfiguration>();
            Assert.Equal(FabricaAppPruebas.ConexionFalsa, config.GetConnectionString("DefaultConnection"));
        }

        [Fact]
        public void PoliticaGlobal_ExigeUsuarioAutenticado()
        {
            var opciones = _fabrica.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
            Assert.NotNull(opciones.FallbackPolicy);
            Assert.Contains(opciones.FallbackPolicy!.Requirements,
                r => r is Microsoft.AspNetCore.Authorization.Infrastructure.DenyAnonymousAuthorizationRequirement);
        }

        [Fact]
        public async Task RedireccionAlLogin_ConservaLaRutaOriginalEnReturnUrl()
        {
            var respuesta = await EnviarAsync("GET /CitaADO/Edit/5?x=1", Anonimo);

            Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
            Assert.Equal("/Auth/Login", respuesta.Headers.Location!.AbsolutePath);
            Assert.Contains("ReturnUrl=%2FCitaADO%2FEdit%2F5%3Fx%3D1", respuesta.Headers.Location.Query);
        }

        [Theory]
        [InlineData(Anonimo)]
        [InlineData(Roles.Paciente)]
        [InlineData(Roles.Doctor)]
        public async Task AccessDenied_Devuelve403ConMensajeEnEspanol(string perfil)
        {
            var respuesta = await EnviarAsync("GET /Home/AccessDenied", perfil);
            var html = await respuesta.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
            Assert.Contains("No tiene permiso para acceder a esta sección.", html);
        }

        [Fact]
        public async Task PanelDelPaciente_VerMisCitasApuntaACitaADO()
        {
            var respuesta = await EnviarAsync("GET /", Roles.Paciente);
            var html = await respuesta.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Contains("href=\"/CitaADO?vista=miscitas\" class=\"btn btn-primary\">Ver Mis Citas", html);
            Assert.DoesNotContain("href=\"/Citas\"", html);
        }

        private async Task<HttpResponseMessage> EnviarAsync(string metodoYRuta, string perfil)
        {
            var partes = metodoYRuta.Split(' ', 2);
            var peticion = new HttpRequestMessage(new HttpMethod(partes[0]), partes[1]);
            if (perfil != Anonimo)
            {
                peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, perfil);
            }
            if (partes[0] == "POST")
            {
                // POST vacío y sin token antiforgery: si la acción lo valida responde 400,
                // y si no, falla al no haber BD. En ningún caso se escribe nada.
                peticion.Content = new FormUrlEncodedContent(new Dictionary<string, string>());
            }
            return await _cliente.SendAsync(peticion);
        }

        private static Resultado? Clasificar(HttpResponseMessage r)
        {
            var codigo = (int)r.StatusCode;
            if (codigo is >= 300 and < 400)
            {
                // La cookie redirige con URL absoluta; RedirectToAction de las acciones, con URL relativa
                var location = r.Headers.Location;
                var destino = location is null ? ""
                    : location.IsAbsoluteUri ? location.AbsolutePath
                    : location.OriginalString.Split('?')[0];
                if (destino.Equals("/Auth/Login", StringComparison.OrdinalIgnoreCase)) return Resultado.Login;
                if (destino.Equals("/Home/AccessDenied", StringComparison.OrdinalIgnoreCase)) return Resultado.Denegado;
                return Resultado.Permitido; // redirección propia de la acción
            }
            return codigo switch
            {
                404 => Resultado.NoExiste,
                401 or 403 => null, // la app nunca debería responder así fuera de AccessDenied
                _ => Resultado.Permitido
            };
        }

        private static string Describir(HttpResponseMessage r) =>
            r.Headers.Location is null ? ((int)r.StatusCode).ToString() : $"{(int)r.StatusCode} → {r.Headers.Location}";
    }
}
