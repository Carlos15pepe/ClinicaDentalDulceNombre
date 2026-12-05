using System.Text;
using System.Text.RegularExpressions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Funciones puras para preparar los scripts de Database/ antes de ejecutarlos en la
    // base temporal. No tocan ninguna base de datos (se prueban en ScriptSqlTests).
    public static class ScriptSql
    {
        public const string BaseReal = "bdClinicaDental";

        // Solo se aceptan bases con este nombre: ClinicaPrueba_<8 hex>_tmp
        private static readonly Regex PatronNombreTemporal =
            new(@"^ClinicaPrueba_[0-9a-f]{8}_tmp$", RegexOptions.CultureInvariant);

        // "GO" solo en su línea (con espacios opcionales), sin distinguir mayúsculas
        private static readonly Regex SeparadorGo =
            new(@"^[ \t]*GO[ \t]*$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex UsoBaseReal =
            new(@"\bUSE\s+\[?" + BaseReal + @"\]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Referencias que ejecutarían algo contra la base real: USE [bdClinicaDental] o
        // nombres de tres partes [bdClinicaDental].dbo.X. Mencionarla en un comentario no cuenta.
        private static readonly Regex ReferenciaEjecutableBaseReal =
            new(@"\bUSE\s+\[?" + BaseReal + @"\]?|\[?\b" + BaseReal + @"\]?\s*\.\s*(\[?\w*\]?)\s*\.",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string NuevoNombreTemporal() =>
            $"ClinicaPrueba_{Guid.NewGuid():N}"[..22] + "_tmp";

        public static bool EsNombreTemporalValido(string? nombre) =>
            nombre is not null && PatronNombreTemporal.IsMatch(nombre);

        // Los scripts del repo están en Windows-1252 (ver CLAUDE.md)
        public static string LeerWindows1252(string ruta)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return File.ReadAllText(ruta, Encoding.GetEncoding(1252));
        }

        // Cambia USE [bdClinicaDental] por la base temporal y verifica que no quede
        // ninguna referencia ejecutable a la base real.
        public static string ApuntarABaseTemporal(string script, string baseTemporal)
        {
            if (!EsNombreTemporalValido(baseTemporal))
                throw new ArgumentException($"Nombre de base temporal no permitido: '{baseTemporal}'", nameof(baseTemporal));

            var resultado = UsoBaseReal.Replace(script, $"USE [{baseTemporal}]");

            if (ReferenciaEjecutableBaseReal.IsMatch(resultado))
                throw new InvalidOperationException(
                    $"El script todavía referencia [{BaseReal}] después de reemplazar el USE; no se ejecuta.");

            return resultado;
        }

        // Divide el script en lotes por las líneas GO (como SSMS/sqlcmd) y descarta los vacíos
        public static List<string> DividirEnLotes(string script) =>
            SeparadorGo.Split(script.Replace("\r\n", "\n"))
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .ToList();
    }
}
