using System.ComponentModel.DataAnnotations;

namespace ClinicaDentalDulceNombre.Helpers
{
    /*
        ATRIBUTO DE VALIDACIÓN: DebeSerVerdadero
        DESCRIPCIÓN: Exige que una propiedad bool sea true (ej. casilla de términos marcada)
        NOTA: Solo valida en el servidor. Para validar en el navegador, combinar con [Required],
              que jQuery Validation interpreta en una casilla como "debe estar marcada".
    */
    [AttributeUsage(AttributeTargets.Property)]
    public class DebeSerVerdaderoAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value) => value is true;
    }
}
