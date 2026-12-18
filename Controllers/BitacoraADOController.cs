using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para la bitácora del sistema - Creado por Carlos Rodriguez
    //  Versión inicial con visualización básica 
    //  Agregado filtrado y reportes PDF 
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    [Authorize(Roles = Roles.Personal)]
    public class BitacoraADOController : Controller
    {
        private readonly BitacoraADORepository _repo;
        private readonly PdfGeneratorService _pdfGenerator;

        // Inicializamos el repositorio de bitácora y el servicio de PDF
        public BitacoraADOController(BitacoraADORepository repo, PdfGeneratorService pdfGenerator)
        {
            _repo = repo;
            _pdfGenerator = pdfGenerator;
        }

        // Página principal de la bitácora - muestra todos los registros de auditoría
        public IActionResult Index()
        {
            var bitacora = _repo.GetAll();

            // Cargamos las listas para los dropdowns de filtros
            ViewBag.TiposOperacion = _repo.GetTiposOperacion();
            ViewBag.NombresTabla = _repo.GetNombresTabla();

            return View(bitacora);
        }

        // Aplica filtros a los registros de la bitácora
        [HttpPost]
        public IActionResult Filtrar(Bitacora filtros)
        {
            try
            {
                List<Bitacora> resultados;

                // Filtramos por rango de fechas si se especificó
                if (filtros.FechaInicio.HasValue && filtros.FechaFin.HasValue)
                {
                    if (filtros.FechaInicio > filtros.FechaFin)
                    {
                        TempData["ErrorMessage"] = "La fecha de inicio no puede ser mayor a la fecha fin";
                        return RedirectToAction(nameof(Index));
                    }
                    resultados = _repo.GetByRangoFechas(filtros.FechaInicio.Value, filtros.FechaFin.Value);
                }
                // Filtramos por tipo de operación (INSERT, UPDATE, DELETE)
                else if (!string.IsNullOrEmpty(filtros.TipoOperacionFiltro))
                {
                    resultados = _repo.GetByTipoOperacion(filtros.TipoOperacionFiltro);
                }
                // Filtramos por nombre de tabla
                else if (!string.IsNullOrEmpty(filtros.NombreTablaFiltro))
                {
                    resultados = _repo.GetByNombreTabla(filtros.NombreTablaFiltro);
                }
                // Si no hay filtros específicos, mostramos todo
                else
                {
                    resultados = _repo.GetAll();
                }

                // Si no hay resultados, mostramos un mensaje
                if (!resultados.Any())
                {
                    TempData["WarningMessage"] = "No se encontraron registros con los filtros aplicados";
                }

                // Mantenemos los datos para los dropdowns
                ViewBag.TiposOperacion = _repo.GetTiposOperacion();
                ViewBag.NombresTabla = _repo.GetNombresTabla();

                return View("Index", resultados);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error en Filtrar: {ex.Message}");
                TempData["ErrorMessage"] = $"Error al aplicar filtros: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // Página para generar reportes en PDF
        public IActionResult Reportes()
        {
            return View();
        }

        // Genera un reporte PDF con toda la bitácora
        public IActionResult GenerarReporteCompleto()
        {
            try
            {
                var bitacora = _repo.GetAll();
                var pdfBytes = _pdfGenerator.GenerarReporteBitacora(bitacora);

                // El nombre del archivo incluye la fecha para evitar duplicados
                string nombreArchivo = $"Reporte_Bitacora_Completo_{HoraCostaRica.Ahora:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
            }
        }

        // Genera reporte PDF filtrado por fechas
        [HttpPost]
        public IActionResult GenerarReportePorFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            try
            {
                // Validamos que las fechas tengan sentido
                if (fechaInicio > fechaFin)
                {
                    TempData["ErrorMessage"] = "La fecha de inicio no puede ser mayor a la fecha fin";
                    return RedirectToAction(nameof(Reportes));
                }

                var bitacora = _repo.GetByRangoFechas(fechaInicio, fechaFin);

                // Verificamos que haya datos en el rango seleccionado
                if (!bitacora.Any())
                {
                    TempData["ErrorMessage"] = "No hay registros en el rango de fechas seleccionado";
                    return RedirectToAction(nameof(Reportes));
                }

                var pdfBytes = _pdfGenerator.GenerarReporteBitacora(bitacora, fechaInicio, fechaFin);

                string nombreArchivo = $"Reporte_Bitacora_{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
            }
        }

        // Limpia los filtros y vuelve a mostrar todos los registros
        public IActionResult LimpiarFiltros()
        {
            return RedirectToAction(nameof(Index));
        }
    }
}