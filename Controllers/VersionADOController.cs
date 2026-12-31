using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de versiones - Creado por Carlos Rodriguez
    //   Gestión completa del control de versiones del sistema
    //  Reportes PDF y estadísticas del sistema
    // 
    [Authorize]
    public class VersionADOController : Controller
    {
        private readonly VersionADORepository _repo;
        private readonly PdfGeneratorService _pdfGenerator;
        private readonly ILogger<VersionADOController> _logger;

        // Inicializamos las dependencias necesarias
        // El repo maneja la BD, el PDF service genera reportes y el logger para registrar eventos
        public VersionADOController(
            VersionADORepository repo,
            PdfGeneratorService pdfGenerator,
            ILogger<VersionADOController> logger)
        {
            _repo = repo;
            _pdfGenerator = pdfGenerator;
            _logger = logger;
        }

        // Página principal - muestra la versión actual del sistema
        // Agregar información de cambios recientes en próximas versiones
        // Pública: el enlace "Versión" del menú se muestra también sin sesión
        [AllowAnonymous]
        public IActionResult Index()
        {
            try
            {
                var versionActual = _repo.GetVersionActual();
                var sistemaInfo = _repo.GetSistemaInfo();

                ViewBag.SistemaInfo = sistemaInfo;
                return View(versionActual);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Index de VersionADO");
                TempData["ErrorMessage"] = "Error al cargar la información de versión.";
                return View(new VersionInfo());
            }
        }

        // Muestra el historial completo de todas las versiones
        // Útil para ver la evolución del sistema a lo largo del tiempo
        public IActionResult Historial()
        {
            try
            {
                var versiones = _repo.GetAllVersiones();
                return View(versiones);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Historial de VersionADO");
                TempData["ErrorMessage"] = "Error al cargar el historial de versiones.";
                return View(new List<VersionInfo>());
            }
        }

        // Muestra los detalles específicos de una versión
        // Incluye información adicional del sistema en esa versión
        public IActionResult Detalles(int id)
        {
            try
            {
                var version = _repo.GetVersionById(id);

                if (version == null)
                {
                    TempData["ErrorMessage"] = "La versión solicitada no existe.";
                    return RedirectToAction(nameof(Historial));
                }

                ViewBag.SistemaInfo = _repo.GetSistemaInfo();
                return View(version);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Detalles de VersionADO");
                TempData["ErrorMessage"] = "Error al cargar los detalles de la versión.";
                return RedirectToAction(nameof(Historial));
            }
        }

        // Genera un reporte PDF rápido con información del sistema
        // Incluye versión actual y datos generales
        public IActionResult Reporte()
        {
            try
            {
                var versionActual = _repo.GetVersionActual();
                var sistemaInfo = _repo.GetSistemaInfo();
                var historial = _repo.GetAllVersiones();

                var pdfBytes = _pdfGenerator.GenerarReporteVersion(versionActual, sistemaInfo, historial);

                string nombreArchivo = $"Reporte_Version_{HoraCostaRica.Ahora:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Reporte de VersionADO");
                TempData["ErrorMessage"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // Página de reportes avanzados - muestra todas las opciones disponibles
        // Incluye estadísticas y datos completos del sistema
        public IActionResult Reportes()
        {
            try
            {
                var versionActual = _repo.GetVersionActual();
                var sistemaInfo = _repo.GetSistemaInfo();
                var historial = _repo.GetAllVersiones();
                var estadisticas = _repo.GetEstadisticasVersiones();

                ViewBag.SistemaInfo = sistemaInfo;
                ViewBag.Historial = historial;
                ViewBag.Estadisticas = estadisticas;

                return View(versionActual);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Reportes de VersionADO");
                TempData["ErrorMessage"] = "Error al cargar la página de reportes.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Genera un reporte PDF completo del sistema
        // Incluye versión actual, historial completo y estadísticas
        public IActionResult GenerarReporteCompleto()
        {
            try
            {
                var versionActual = _repo.GetVersionActual();
                var sistemaInfo = _repo.GetSistemaInfo();
                var historial = _repo.GetAllVersiones();

                var pdfBytes = _pdfGenerator.GenerarReporteVersion(versionActual, sistemaInfo, historial);

                string nombreArchivo = $"Reporte_Version_Completo_{HoraCostaRica.Ahora:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GenerarReporteCompleto de VersionADO");
                TempData["ErrorMessage"] = "Error al generar el reporte completo: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
            }
        }

        // Genera un reporte PDF solo de la versión actual
        // Más ligero y enfocado en la información actual del sistema
        public IActionResult GenerarReporteActual()
        {
            try
            {
                var versionActual = _repo.GetVersionActual();
                var sistemaInfo = _repo.GetSistemaInfo();

                var pdfBytes = _pdfGenerator.GenerarReporteVersion(versionActual, sistemaInfo, null);

                string nombreArchivo = $"Reporte_Version_Actual_{HoraCostaRica.Ahora:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GenerarReporteActual de VersionADO");
                TempData["ErrorMessage"] = "Error al generar el reporte actual: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
            }
        }
    }
}