using System.Data;
using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Data
{
    // Parámetro estándar @p_mensaje_error de los procedimientos de escritura.
    // Cuando el procedimiento cae en su CATCH devuelve @p_respuesta = -1 y en
    // @p_mensaje_error el número, procedimiento, línea y mensaje del error de SQL Server.
    // Ese texto va SOLO al log del servidor: puede contener datos del registro
    // (p. ej. el valor duplicado). Al usuario se le muestra un mensaje genérico.
    public static class ErrorProcedimiento
    {
        public const string NombreParametro = "@p_mensaje_error";

        // Mismo tamaño que en el procedimiento: NVARCHAR(4000)
        public static SqlParameter CrearParametro() =>
            new SqlParameter(NombreParametro, SqlDbType.NVarChar, 4000)
            {
                Direction = ParameterDirection.Output
            };

        // Texto para el log; nunca null aunque el procedimiento no haya llenado el parámetro
        public static string Leer(SqlParameter parametro) =>
            parametro.Value is string mensaje && !string.IsNullOrWhiteSpace(mensaje)
                ? mensaje
                : "(el procedimiento no devolvió detalle del error)";
    }
}
