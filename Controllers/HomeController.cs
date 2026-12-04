using System.Diagnostics;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador principal de la aplicación
    // Aquí manejamos las páginas que todos ven al entrar.
    // Las acciones existentes son públicas ([AllowAnonymous]); una acción nueva
    // queda protegida por defecto gracias al [Authorize] del controlador.
    [Authorize]
    public class HomeController : Controller
    {
        // Nuestro sistema de registro - como un diario donde anotamos lo importante
        private readonly ILogger<HomeController> _logger;

        // Entorno web: nos da la ruta real de wwwroot sin depender del directorio actual
        private readonly IWebHostEnvironment _env;

        // Al crear el controlador, recibimos el logger listo para usar
        // Es como tener un asistente que toma notas de todo lo que pasa
        public HomeController(ILogger<HomeController> logger, IWebHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        // Página de inicio - lo primero que ven los usuarios al llegar
        // Es como el recibidor de nuestra clínica virtual
        [AllowAnonymous]
        public IActionResult Index()
        {
            return View();
        }

        // Permite descargar el manual de usuario en PDF
        // Los usuarios pueden llevarse las instrucciones del sistema
        [AllowAnonymous]
        public IActionResult DescargarManual()
        {
            try
            {
                // Buscamos el archivo en wwwroot/documentos (WebRootPath funciona
                // aunque la app se ejecute desde otra carpeta, p. ej. IIS o un servicio)
                string filePath = Path.Combine(_env.WebRootPath, "documentos", "ManualdeUsuarioClinicaDentalDulceNombre.pdf");

                // Verificamos que el archivo realmente exista
                if (!System.IO.File.Exists(filePath))
                {
                    _logger.LogError($"Archivo de manual no encontrado: {filePath}");
                    TempData["ErrorDescarga"] = "El manual no está disponible en este momento.";
                    return RedirectToAction("Index");
                }

                // Le decimos al navegador que es un PDF
                string mimeType = "application/pdf";

                // Leemos el archivo y lo entregamos para descarga
                byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
                return File(fileBytes, mimeType, "Manual_Usuario_Clinica_Dental.pdf");
            }
            catch (Exception ex)
            {
                // Si algo sale mal, lo anotamos y mostramos un mensaje amigable
                _logger.LogError(ex, "Error al descargar el manual de usuario");
                TempData["ErrorDescarga"] = "Error al descargar el manual. Contacte al administrador.";
                return RedirectToAction("Index");
            }
        }

        // Página de políticas de privacidad - aquí explicamos cómo cuidamos los datos
        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        // Página a la que redirige la cookie de autenticación (AccessDeniedPath)
        // cuando un usuario con sesión intenta entrar a una sección de otro rol
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        // Página que muestra cuando ocurre un error inesperado
        // En lugar de detalles técnicos, damos una experiencia tranquila al usuario
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
