using System.Data;
using ClinicaDentalDulceNombre.Data;

namespace ClinicaDentalDulceNombre.Tests
{
    public class ErrorProcedimientoTests
    {
        [Fact]
        public void CrearParametro_CoincideConLaFirmaDelProcedimiento()
        {
            var p = ErrorProcedimiento.CrearParametro();

            Assert.Equal("@p_mensaje_error", p.ParameterName);
            Assert.Equal(SqlDbType.NVarChar, p.SqlDbType);
            Assert.Equal(4000, p.Size);
            Assert.Equal(ParameterDirection.Output, p.Direction);
        }

        [Fact]
        public void Leer_DevuelveElMensajeDelProcedimiento()
        {
            var p = ErrorProcedimiento.CrearParametro();
            p.Value = "Error 2627 en sp_guardar_paciente, línea 30: Violation of UNIQUE KEY";

            Assert.Equal("Error 2627 en sp_guardar_paciente, línea 30: Violation of UNIQUE KEY",
                ErrorProcedimiento.Leer(p));
        }

        public static IEnumerable<object?[]> ValoresSinDetalle() => new[]
        {
            new object?[] { null },
            new object?[] { DBNull.Value },
            new object?[] { "" },
            new object?[] { "   " }
        };

        [Theory]
        [MemberData(nameof(ValoresSinDetalle))]
        public void Leer_SinDetalle_DevuelveTextoFijoNoNulo(object? valor)
        {
            var p = ErrorProcedimiento.CrearParametro();
            p.Value = valor;

            Assert.Equal("(el procedimiento no devolvió detalle del error)", ErrorProcedimiento.Leer(p));
        }
    }
}
