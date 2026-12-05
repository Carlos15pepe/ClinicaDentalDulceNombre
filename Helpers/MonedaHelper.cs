using System.Globalization;

namespace ClinicaDentalDulceNombre.Helpers
{
    /*
        HELPER: MonedaHelper
        DESCRIPCIÓN: Montos en colones con el formato de Costa Rica (es-CR), p. ej. "₡25 000,00".
                     La cultura es fija: no depende del idioma configurado en el servidor (con
                     ToString("C2") sin cultura, un servidor en inglés mostraba "$").
                     Sin monto se muestra "—" (nunca "$0.00" ni "₡0,00": cero no es lo mismo
                     que "no se registró").
        USO: vistas de diagnósticos y reporte PDF (que dibuja "₡" con una fuente que lo tiene;
             ver PdfGeneratorService.FuenteMonto).
    */
    public static class MonedaHelper
    {
        public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");

        public const string SinMonto = "—";

        public const char SimboloColon = '₡'; // ₡

        public static string Formatear(decimal? monto) =>
            monto is { } valor ? valor.ToString("C2", Cultura) : SinMonto;
    }
}
