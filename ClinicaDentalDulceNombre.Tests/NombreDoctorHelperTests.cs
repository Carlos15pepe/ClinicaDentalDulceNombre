using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Tests
{
    public class NombreDoctorHelperTests
    {
        [Theory]
        [InlineData("Katherine Solano Rodriguez", "Dr(a). Katherine Solano Rodriguez")]
        [InlineData("  Luis Mora  ", "Dr(a). Luis Mora")]
        [InlineData("Dr. Katherine Solano Rodriguez", "Dr. Katherine Solano Rodriguez")]
        [InlineData("Dra. Ana Mora", "Dra. Ana Mora")]
        [InlineData("dra ana mora", "dra ana mora")]
        [InlineData("DR. LUIS", "DR. LUIS")]
        [InlineData("Dr(a). Sofía Vargas", "Dr(a). Sofía Vargas")]
        [InlineData("Doctora Sofía Vargas", "Doctora Sofía Vargas")]
        [InlineData("Doctor Luis", "Doctor Luis")]
        [InlineData("Drake Ramírez", "Dr(a). Drake Ramírez")]        // "Dr" como parte de un nombre
        [InlineData("Draco Méndez", "Dr(a). Draco Méndez")]
        [InlineData("Doctorado Pérez", "Dr(a). Doctorado Pérez")]
        public void ConTitulo_NoDuplicaElTitulo(string nombre, string esperado)
        {
            Assert.Equal(esperado, NombreDoctorHelper.ConTitulo(nombre));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ConTitulo_SinNombre_DevuelveVacio(string? nombre)
        {
            Assert.Equal(string.Empty, NombreDoctorHelper.ConTitulo(nombre));
        }
    }
}
