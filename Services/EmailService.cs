using System.Threading.Tasks;

namespace ClinicaDentalDulceNombre.Services
{
    /*
        INTERFACE: IEmailService
        DESCRIPCIÓN: Define el contrato para los servicios de envío de correos electrónicos del sistema
        FUNCIONALIDADES: Envío de emails de recuperación de contraseña y emails genéricos
        ALCANCE: Proporciona la base para implementaciones reales y de desarrollo del servicio de email
    */
    public interface IEmailService
    {
        /*
            MÉTODO: SendPasswordResetEmailAsync
            DESCRIPCIÓN: Envía un email de recuperación de contraseña al usuario
            PARÁMETROS: email (destinatario), userName (nombre de usuario), resetLink (enlace de recuperación)
            RETORNO: bool indicando éxito o fallo del envío
            USO: Para el flujo de recuperación de contraseña del sistema
        */
        Task<bool> SendPasswordResetEmailAsync(string email, string userName, string resetLink);

        /*
            MÉTODO: SendEmailAsync
            DESCRIPCIÓN: Envía un email genérico con cualquier contenido
            PARÁMETROS: toEmail (destinatario), subject (asunto), body (cuerpo), isHtml (indicador de formato HTML)
            RETORNO: bool indicando éxito o fallo del envío
            USO: Para envío de notificaciones, confirmaciones y comunicaciones generales del sistema
        */
        Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true);
    }
}