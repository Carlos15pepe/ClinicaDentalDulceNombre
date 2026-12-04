using ClinicaDentalDulceNombre.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicaDentalDulceNombre.Tests.Autorizacion
{
    // Los repositorios se resuelven desde el contenedor de Program.cs (sin conectarse a la base:
    // los constructores solo leen la cadena de conexión)
    public class RegistroServiciosTests : IClassFixture<FabricaAppPruebas>
    {
        private readonly FabricaAppPruebas _fabrica;

        public RegistroServiciosTests(FabricaAppPruebas fabrica) => _fabrica = fabrica;

        [Fact]
        public void OdontogramaADORepository_EstaRegistradoComoScoped()
        {
            using var alcance1 = _fabrica.Services.CreateScope();
            using var alcance2 = _fabrica.Services.CreateScope();

            var a = alcance1.ServiceProvider.GetRequiredService<OdontogramaADORepository>();
            var b = alcance1.ServiceProvider.GetRequiredService<OdontogramaADORepository>();
            var c = alcance2.ServiceProvider.GetRequiredService<OdontogramaADORepository>();

            Assert.Same(a, b);
            Assert.NotSame(a, c);
        }
    }
}
