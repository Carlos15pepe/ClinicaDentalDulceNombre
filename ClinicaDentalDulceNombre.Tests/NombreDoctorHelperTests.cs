using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Tests.Integracion;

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

        // Ninguna vista escribe el título a mano delante de un nombre dinámico ("Dr. <strong>@ViewBag..."):
        // si el nombre ya lo trae sale "Dr. Dr. Katherine". Hay que usar NombreDoctorHelper.ConTitulo.
        public static IEnumerable<object[]> TitulosEscritosAMano()
        {
            var raiz = Path.GetDirectoryName(BaseDatosTemporalFixture.RutaDatabase)!;
            var patron = new Regex(@"\b(Dr\(a\)|Dra|Dr|Doctora|Doctor)\.?[ \t]*(<[^>@]*>[ \t]*)*@(?!\*)", RegexOptions.IgnoreCase);
            return Directory.EnumerateFiles(Path.Combine(raiz, "Views"), "*.cshtml", SearchOption.AllDirectories)
                .SelectMany(v => File.ReadLines(v)
                    .Where(l => patron.IsMatch(l))
                    .Select(l => new object[] { Path.GetRelativePath(raiz, v).Replace('\\', '/'), l.Trim() }))
                .DefaultIfEmpty(new object[] { "(ninguna)", "" });
        }

        [Theory]
        [MemberData(nameof(TitulosEscritosAMano))]
        public void Vistas_NoAnteponenElTituloAMano(string vista, string linea)
        {
            Assert.True(vista == "(ninguna)", $"{vista}: {linea}");
        }
    }
}
