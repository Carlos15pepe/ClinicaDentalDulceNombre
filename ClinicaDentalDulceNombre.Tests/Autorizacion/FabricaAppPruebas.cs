using System.Security.Claims;
using System.Text.Encodings.Web;
using ClinicaDentalDulceNombre.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicaDentalDulceNombre.Tests.Autorizacion
{
    // Levanta la app real en memoria (Program.cs, middleware, filtros, cookie de autenticación)
    // con dos cambios para poder probar la autorización sin login ni base de datos:
    //  1. La cadena de conexión apunta a un servidor inexistente: ninguna prueba toca bdClinicaDental.
    //     Las acciones que consultan la BD fallan rápido (500 o su propio manejo de errores),
    //     lo cual igual demuestra que la petición pasó la autorización.
    //  2. La identidad sale del encabezado X-Rol-Prueba en lugar de la cookie.
    //     El challenge y el forbid siguen siendo los de la cookie real, así que las
    //     redirecciones a /Auth/Login y /Home/AccessDenied son las de producción.
    // HomeController se usa como TEntryPoint solo para ubicar el ensamblado de la app web
    // (el Program de top-level statements es internal).
    public class FabricaAppPruebas : WebApplicationFactory<HomeController>
    {
        public const string ConexionFalsa =
            "Server=tcp:127.0.0.1,1;Database=SinBaseDeDatos;Connect Timeout=1;TrustServerCertificate=True";

        public const string EncabezadoRol = "X-Rol-Prueba";

        // Id del usuario (NameIdentifier); si no se envía, "1"
        public const string EncabezadoId = "X-Id-Prueba";

        // Valor fijo del claim InicioSesion (UTC, formato "o" como en AuthController.Login)
        public const string InicioSesion = "2026-12-17T15:30:00.0000000Z";

        // FabricaAppBaseTemporal la cambia por la base temporal de LocalDB
        protected virtual string CadenaConexion => ConexionFalsa;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            // Se agrega al final de la configuración, así que gana sobre appsettings.json
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = CadenaConexion
                }));

            builder.ConfigureLogging(logging => logging.ClearProviders());

            builder.ConfigureServices(services =>
            {
                services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, AutenticacionPorRolDePrueba>("Prueba", _ => { });

                // Solo la autenticación usa el esquema de prueba; challenge/forbid quedan con la cookie
                services.PostConfigure<AuthenticationOptions>(o => o.DefaultAuthenticateScheme = "Prueba");
            });
        }

        // Cliente que no sigue redirecciones, para poder inspeccionar el Location
        public HttpClient CrearCliente() => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
    }

    // Autentica con el rol del encabezado X-Rol-Prueba, con los mismos claims que emite AuthController.
    // Sin encabezado no hay usuario (anónimo).
    public class AutenticacionPorRolDePrueba : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public AutenticacionPorRolDePrueba(
            IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(FabricaAppPruebas.EncabezadoRol, out var valor))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var rol = valor.ToString();
            var id = Request.Headers.TryGetValue(FabricaAppPruebas.EncabezadoId, out var idEnviado) ? idEnviado.ToString() : "1";
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id),
                new Claim(ClaimTypes.Name, "Usuario de Prueba"),
                new Claim(ClaimTypes.Email, "prueba@ejemplo.com"),
                new Claim(ClaimTypes.Role, rol),
                new Claim("TipoUsuario", rol),
                new Claim("UserId", id),
                new Claim(AuthController.ClaimInicioSesion, FabricaAppPruebas.InicioSesion)
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }
}
