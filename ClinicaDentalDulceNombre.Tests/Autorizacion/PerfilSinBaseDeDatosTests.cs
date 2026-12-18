using System.Net;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Tests.Autorizacion
{
    // Perfil cuando la base de datos no responde (FabricaAppPruebas apunta a un servidor
    // inexistente): la página se muestra con el aviso, sin números ni datos inventados.
    public class PerfilSinBaseDeDatosTests : IClassFixture<FabricaAppPruebas>
    {
        private readonly FabricaAppPruebas _fabrica;

        public PerfilSinBaseDeDatosTests(FabricaAppPruebas fabrica) => _fabrica = fabrica;

        [Theory]
        [InlineData(Roles.Paciente)]
        [InlineData(Roles.Doctor)]
        public async Task SinBaseDeDatos_MuestraElAvisoEnLugarDeEstadisticasInventadas(string rol)
        {
            using var cliente = _fabrica.CrearCliente();
            using var peticion = new HttpRequestMessage(HttpMethod.Get, "/Perfil");
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);

            using var r = await cliente.SendAsync(peticion);
            var html = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());

            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            Assert.Contains("No se pudieron cargar sus estadísticas.", html);
            Assert.DoesNotContain("data-citas-proximas", html);
            Assert.DoesNotContain("+123 456 7890", html);
            Assert.DoesNotContain("Odontología General", html);
            Assert.DoesNotContain("Debug Info", html);
            Assert.DoesNotContain("console.log", html);
        }
    }
}
