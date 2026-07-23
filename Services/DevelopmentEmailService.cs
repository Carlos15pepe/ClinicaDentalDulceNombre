using ClinicaDentalDulceNombre.Models;
using Microsoft.Extensions.Options;
using System.IO;
using System.Threading.Tasks;

namespace ClinicaDentalDulceNombre.Services
{
    /*
        SERVICIO: DevelopmentEmailService
        DESCRIPCIÓN: Servicio de correo electrónico para entornos de desarrollo que simula el envío de emails
        FUNCIONALIDADES: Simulación de envío de emails, registro en logs y guardado de enlaces en archivos temporales
        ALCANCE: Proporciona un sustituto seguro para el servicio de email en entornos de desarrollo y testing
    */
    public class DevelopmentEmailService : IEmailService
    {
        // Logger para registro de actividades
        private readonly ILogger<DevelopmentEmailService> _logger;

        // Configuración de email (aunque no se use para envío real)
        private readonly EmailSettings _emailSettings;

        /*
            CONSTRUCTOR: Inicializa el servicio con configuración y logger
            CONFIGURACIÓN: Recibe configuración de email y sistema de logging por inyección de dependencias
        */
        public DevelopmentEmailService(IOptions<EmailSettings> emailSettings, ILogger<DevelopmentEmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        /*
            MÉTODO: SendPasswordResetEmailAsync
            DESCRIPCIÓN: Simula el envío de un email de recuperación de contraseña
            SEGURIDAD: No envía emails reales, solo registra la información y guarda enlaces en archivos temporales
            USO: Para desarrollo y testing del flujo de recuperación de contraseña sin enviar emails reales
        */
        public async Task<bool> SendPasswordResetEmailAsync(string email, string userName, string resetLink)
        {
            try
            {
                _logger.LogInformation("=== 📧 EMAIL DE DESARROLLO (NO ENVIADO) ===");
                _logger.LogInformation($"Para: {email}");
                _logger.LogInformation($"Asunto: Recuperación de Contraseña - Clínica Dental Dulce Nombre");
                _logger.LogInformation($"Usuario: {userName}");
                _logger.LogInformation($"Enlace de recuperación: {resetLink}");
                _logger.LogInformation("=== FIN EMAIL DE DESARROLLO ===");

                // Guardar el enlace en un archivo temporal para desarrollo
                var tempFile = Path.Combine(Path.GetTempPath(), "clinica_reset_link.txt");
                await System.IO.File.WriteAllTextAsync(tempFile, resetLink);
                _logger.LogInformation($"Enlace guardado en: {tempFile}");

                return await Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en DevelopmentEmailService");
                return false;
            }
        }

        /*
            MÉTODO: SendEmailAsync
            DESCRIPCIÓN: Simula el envío de un email genérico con cualquier contenido
            FLEXIBILIDAD: Soporta tanto contenido HTML como texto plano
            USO: Para testing de cualquier funcionalidad que requiera envío de emails en desarrollo
        */
        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            _logger.LogInformation($"=== 📧 EMAIL SIMULADO: {subject} ===");
            _logger.LogInformation($"Para: {toEmail}");
            _logger.LogInformation($"Contenido (primeros 200 chars): {body?.Substring(0, Math.Min(200, body?.Length ?? 0))}...");
            _logger.LogInformation("=== FIN EMAIL SIMULADO ===");

            return await Task.FromResult(true);
        }
    }
}
