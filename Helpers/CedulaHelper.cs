namespace ClinicaDentalDulceNombre.Helpers
{
    /*
        HELPER: CedulaHelper
        DESCRIPCIÓN: Normaliza, valida y da formato a la cédula física costarricense
        ALMACENAMIENTO: 9 dígitos sin guiones (ej. 102340567); el primer dígito va de 1 a 9
        PRESENTACIÓN: X-XXXX-XXXX (ej. 1-0234-0567)
    */
    public static class CedulaHelper
    {
        // Acepta 102340567, 1-0234-0567, 1 0234 0567 y la forma con cero inicial 01-0234-0567
        public const string PatronEntrada = @"^\s*0?[1-9][-\s]?\d{4}[-\s]?\d{4}\s*$";

        public const string MensajeFormatoInvalido =
            "Formato de cédula inválido. Use la cédula física de 9 dígitos, por ejemplo 1-0234-0567";

        /*
            MÉTODO: Normalizar
            DESCRIPCIÓN: Quita guiones y espacios; convierte la forma de 10 dígitos con 0 inicial a 9 dígitos
            RETORNO: null si el valor está vacío
        */
        public static string? Normalizar(string? cedula)
        {
            if (string.IsNullOrWhiteSpace(cedula))
                return null;

            var limpia = new string(cedula.Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray());

            if (limpia.Length == 10 && limpia[0] == '0')
                limpia = limpia.Substring(1);

            return limpia.Length == 0 ? null : limpia;
        }

        // Valida una cédula física: 9 dígitos (después de normalizar), sin 0 inicial
        public static bool EsValida(string? cedula)
        {
            var normalizada = Normalizar(cedula);
            return normalizada != null
                && normalizada.Length == 9
                && normalizada.All(char.IsAsciiDigit)
                && normalizada[0] != '0';
        }

        // Da formato X-XXXX-XXXX; si el valor no es válido lo devuelve sin cambios
        public static string Formatear(string? cedula)
        {
            if (!EsValida(cedula))
                return cedula ?? string.Empty;

            var n = Normalizar(cedula)!;
            return $"{n[0]}-{n.Substring(1, 4)}-{n.Substring(5, 4)}";
        }
    }
}
