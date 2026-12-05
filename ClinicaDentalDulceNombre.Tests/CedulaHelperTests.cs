using System.ComponentModel.DataAnnotations;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Tests
{
    public class CedulaHelperTests
    {
        // Mismo atributo que usan Paciente y RegisterViewModel para validar en el servidor
        private static readonly RegularExpressionAttribute Patron =
            new(CedulaHelper.PatronEntrada) { ErrorMessage = CedulaHelper.MensajeFormatoInvalido };

        [Theory]
        [InlineData("111112222", "111112222", "1-1111-2222")]
        [InlineData("1-1111-2222", "111112222", "1-1111-2222")]
        [InlineData("01-1111-2222", "111112222", "1-1111-2222")]
        [InlineData("1 1111 2222", "111112222", "1-1111-2222")]
        [InlineData("102340567", "102340567", "1-0234-0567")]
        public void CedulasValidas_SeNormalizanValidanYFormatean(string entrada, string normalizada, string formateada)
        {
            Assert.True(Patron.IsValid(entrada), $"[RegularExpression] rechazó '{entrada}'");
            Assert.Equal(normalizada, CedulaHelper.Normalizar(entrada));
            Assert.True(CedulaHelper.EsValida(entrada));
            Assert.Equal(formateada, CedulaHelper.Formatear(entrada));
        }

        [Theory]
        [InlineData("1-1111-222")]     // 8 dígitos
        [InlineData("1-1111-22222")]   // 10 dígitos sin 0 inicial
        [InlineData("0-1111-2222")]    // empieza con 0
        [InlineData("1-1111")]         // incompleta (como al presionar Enter a medio escribir)
        [InlineData("1-ABCD-2222")]    // letras
        [InlineData("1–1111–2222")]    // guion largo (en dash), no es '-'
        public void CedulasInvalidas_SonRechazadas(string entrada)
        {
            Assert.False(Patron.IsValid(entrada), $"[RegularExpression] aceptó '{entrada}'");
            Assert.False(CedulaHelper.EsValida(entrada));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void CedulaVacia_SeNormalizaANull(string? entrada)
        {
            Assert.Null(CedulaHelper.Normalizar(entrada));
            Assert.False(CedulaHelper.EsValida(entrada));
        }

        [Fact]
        public void RegisterViewModel_AceptaCedulaConGuiones()
        {
            var modelo = new RegisterViewModel
            {
                Nombre = "Juan Prueba",
                Cedula = "1-1111-2222",
                Email = "juan.prueba1@test.com",
                Telefono = "88881234",
                FechaNacimiento = new DateTime(1990, 3, 15),
                Password = "Prueba123",
                ConfirmPassword = "Prueba123",
                AceptaTerminos = true
            };

            var errores = new List<ValidationResult>();
            var valido = Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, validateAllProperties: true);

            Assert.True(valido, string.Join("; ", errores.Select(e => e.ErrorMessage)));
        }
    }
}
