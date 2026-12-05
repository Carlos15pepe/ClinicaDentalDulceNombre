using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Tests.Autorizacion;

namespace ClinicaDentalDulceNombre.Tests
{
    public class PacienteValidacionTests : IClassFixture<FabricaAppPruebas>
    {
        private readonly FabricaAppPruebas _fabrica;

        public PacienteValidacionTests(FabricaAppPruebas fabrica) => _fabrica = fabrica;

        private static List<ValidationResult> Validar(Paciente paciente)
        {
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(paciente, new ValidationContext(paciente), resultados, validateAllProperties: true);
            return resultados;
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Nombre_Vacio_EsInvalidoConMensajeEnEspanol(string? nombre)
        {
            var errores = Validar(new Paciente { Nombre = nombre, Email = "a@b.com" });

            var error = Assert.Single(errores, e => e.MemberNames.Contains(nameof(Paciente.Nombre)));
            Assert.Equal("El nombre es obligatorio", error.ErrorMessage);
        }

        [Fact]
        public void Nombre_ConValor_EsValido()
        {
            Assert.Empty(Validar(new Paciente { Nombre = "Ana Rodríguez", Email = "a@b.com" }));
        }

        // Formulario real (app en memoria, sin BD): el error se ve en la misma pantalla
        // y no queda un TempData pendiente que aparezca después en otra página.
        [Theory]
        [InlineData("/PacienteADO/Create")]
        [InlineData("/PacienteADO/Edit/1")]
        public async Task FormularioSinNombre_MuestraErrorEnElCampoYNoDejaTempData(string ruta)
        {
            var cliente = _fabrica.CrearCliente();
            cliente.DefaultRequestHeaders.Add(FabricaAppPruebas.EncabezadoRol, Roles.Doctor);

            // El token antiforgery sale del formulario de creación (Edit GET necesita la BD)
            var formulario = await (await cliente.GetAsync("/PacienteADO/Create")).Content.ReadAsStringAsync();
            var token = Regex.Match(formulario,
                "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            Assert.NotEmpty(token);

            var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Paciente_id"] = "1", ["Rol_id"] = "2", ["Nombre"] = "", ["Email"] = "a@b.com",
                ["Activo"] = "true", ["__RequestVerificationToken"] = token
            }));
            var html = await respuesta.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Contains("El nombre es obligatorio", html);
            Assert.False(
                respuesta.Headers.TryGetValues("Set-Cookie", out var cookies)
                && cookies.Any(c => c.StartsWith(".AspNetCore.Mvc.CookieTempDataProvider=") && !c.Contains("expires=Thu, 01 Jan 1970")),
                "El formulario inválido no debe guardar TempData");
        }
    }
}
