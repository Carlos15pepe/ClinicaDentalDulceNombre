using System.Text.RegularExpressions;

namespace ClinicaDentalDulceNombre.Helpers
{
    /*
        HELPER: NombreDoctorHelper
        DESCRIPCIÓN: Antepone "Dr(a)." al nombre del doctor solo si el nombre no trae ya un título
                     (Dr., Dra., Dr(a)., Doctor, Doctora), para no mostrar "Dr(a). Dr. Katherine ...".
    */
    public static class NombreDoctorHelper
    {
        public const string Titulo = "Dr(a).";

        // Al inicio: Dr / Dra / Dr(a) con o sin punto, o Doctor / Doctora; seguido de espacio, punto o fin
        private static readonly Regex YaTieneTitulo = new(
            @"^(dr\(a\)|dra|dr|doctora|doctor)(\.|\s|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string ConTitulo(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                return string.Empty;

            var limpio = nombre.Trim();
            return YaTieneTitulo.IsMatch(limpio) ? limpio : $"{Titulo} {limpio}";
        }
    }
}
