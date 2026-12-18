using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de diagnósticos - Creado por Carlos Rodriguez
    //   Versión inicial con CRUD básico
    //  Agregado reportes PDF
    //  Integración con el odontograma: después de crear un diagnóstico se abre el editor
    //  Se quitó la imagen del diagnóstico (el odontograma la reemplaza). La columna
    //  Diagnosticos.imagen sigue en la base, sin uso, hasta una migración futura.
    //
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    //
    // Mensajes al usuario:
    //   - Con redirección: TempData["SuccessMessage"]/["ErrorMessage"] (los muestran Index y Reportes)
    //     o TempData["Success"] (lo muestra _Layout, p. ej. al llegar al editor del odontograma).
    //   - Cuando se devuelve la misma vista (Create/Edit): ModelState. Esas vistas no muestran TempData
    //     y el mensaje aparecería después en otra página.
    //   - ex.Message nunca se muestra (puede traer detalles técnicos o datos): va al log y el usuario
    //     ve un mensaje genérico.
    [Authorize(Roles = Roles.Personal)]
    public class DiagnosticoADOController : Controller
    {
        public const string MensajeErrorGuardar =
            "No se pudo guardar el diagnóstico. Intente nuevamente o contacte al administrador.";

        public const string MensajeErrorReporte =
            "No se pudo generar el reporte. Intente nuevamente o contacte al administrador.";

        private readonly DiagnosticoADORepository _repo;
        private readonly PdfGeneratorService _pdfGenerator;
        private readonly OdontogramaADORepository _odontogramas;
        private readonly ILogger<DiagnosticoADOController> _logger;

        // Inicializamos las dependencias necesarias
        // El repo maneja la BD y el PDF service genera reportes
        public DiagnosticoADOController(DiagnosticoADORepository repo, PdfGeneratorService pdfGenerator,
            OdontogramaADORepository odontogramas, ILogger<DiagnosticoADOController> logger)
        {
            _repo = repo;
            _pdfGenerator = pdfGenerator;
            _odontogramas = odontogramas;
            _logger = logger;
        }

        // Página principal - lista todos los diagnósticos
        // TODO: Agregar paginación cuando haya muchos registros
        public IActionResult Index()
        {
            var diagnosticos = _repo.GetAll();
            return View(diagnosticos);
        }

        // Muestra los detalles de un diagnóstico específico, con la tarjeta de su odontograma
        public IActionResult Details(int id)
        {
            var diagnostico = _repo.GetById(id);
            if (diagnostico == null)
            {
                // Si no encontramos el diagnóstico, mostramos error 404
                return NotFound();
            }

            // null = la consulta todavía no tiene odontograma
            try
            {
                ViewBag.Odontograma = _odontogramas.ObtenerPorDiagnostico(id);
            }
            catch (Exception ex)
            {
                // El diagnóstico se muestra aunque falle la consulta del odontograma
                _logger.LogError(ex, "Error al consultar el odontograma del diagnóstico {IdDiagnostico}", id);
                ViewBag.OdontogramaError = true;
            }
            return View(diagnostico);
        }

        // Formulario para crear nuevo diagnóstico
        // Cargamos las citas completadas y tratamientos para los dropdowns
        public IActionResult Create()
        {
            ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
            ViewBag.Tratamientos = _repo.GetTratamientosActivos();
            return View();
        }

        // Procesa el formulario de creación
        // IMPORTANTE: El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Diagnostico diagnostico)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Primero verificamos que la cita exista
                    var cita = _repo.GetCitaById(diagnostico.IdCita);

                    if (cita == null)
                    {
                        ModelState.AddModelError(nameof(Diagnostico.IdCita), "La cita seleccionada no existe.");
                        return VistaFormulario(diagnostico);
                    }

                    // Asignamos automáticamente paciente y doctor desde la cita
                    // Esto evita que el usuario pueda modificar estos datos
                    diagnostico.IdPaciente = cita.paciente_id;
                    diagnostico.IdDoctor = cita.doctor_id;
                    diagnostico.FechaDiagnostico = HoraCostaRica.Ahora;

                    // Verificamos que no exista ya un diagnóstico para esta cita
                    // Esto pasó una vez y causó problemas de duplicación
                    if (_repo.ExisteDiagnosticoParaCita(diagnostico.IdCita))
                    {
                        ModelState.AddModelError(nameof(Diagnostico.IdCita), "Ya existe un diagnóstico para la cita seleccionada.");
                        return VistaFormulario(diagnostico);
                    }

                    // Insertamos en la base de datos
                    int newId = _repo.Insert(diagnostico);

                    if (newId > 0)
                    {
                        // Insert devuelve 1 si no logró leer el id nuevo: el id se toma de la cita (un
                        // diagnóstico por cita) para no abrir nunca el odontograma de otra consulta
                        var creado = _repo.GetByCitaId(diagnostico.IdCita);
                        if (creado == null)
                        {
                            TempData["SuccessMessage"] = "Diagnóstico creado exitosamente.";
                            return RedirectToAction(nameof(Index));
                        }

                        // Siguiente paso de la consulta: el odontograma (se precarga con el último del paciente)
                        TempData["Success"] = "Diagnóstico creado. Registre ahora el odontograma de la consulta.";
                        return RedirectToAction("Editar", "OdontogramaADO", new { id = creado.IdDiagnostico });
                    }

                    _logger.LogError("No se pudo insertar el diagnóstico de la cita {IdCita} (Insert devolvió {Id})", diagnostico.IdCita, newId);
                    ModelState.AddModelError(string.Empty, MensajeErrorGuardar);
                }
                // Modelo inválido: cada error se muestra junto a su campo y en el resumen de la vista
            }
            catch (Exception ex)
            {
                // La excepción completa va al log; al usuario, solo un mensaje genérico
                _logger.LogError(ex, "Error al crear un diagnóstico para la cita {IdCita}", diagnostico.IdCita);
                ModelState.AddModelError(string.Empty, MensajeErrorGuardar);
            }

            // Si llegamos aquí, algo salió mal - recargamos los dropdowns
            return VistaFormulario(diagnostico);
        }

        // Formulario de edición - mostramos los datos actuales
        public IActionResult Edit(int id)
        {
            var diagnostico = _repo.GetById(id);
            if (diagnostico == null)
            {
                return NotFound();
            }

            return VistaFormulario(diagnostico);
        }

        // Procesa la edición del diagnóstico
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Diagnostico diagnostico)
        {
            if (id != diagnostico.IdDiagnostico)
            {
                return NotFound();
            }

            try
            {
                if (ModelState.IsValid)
                {
                    var diagnosticoActual = _repo.GetById(id);
                    if (diagnosticoActual == null)
                    {
                        return NotFound();
                    }

                    // Preservamos los datos que no vienen del formulario
                    diagnostico.IdPaciente = diagnosticoActual.IdPaciente;
                    diagnostico.IdDoctor = diagnosticoActual.IdDoctor;
                    diagnostico.FechaDiagnostico = diagnosticoActual.FechaDiagnostico;

                    if (_repo.Update(diagnostico))
                    {
                        TempData["SuccessMessage"] = "Diagnóstico actualizado exitosamente.";
                        return RedirectToAction(nameof(Index));
                    }

                    _logger.LogError("No se pudo actualizar el diagnóstico {IdDiagnostico}", id);
                    ModelState.AddModelError(string.Empty, MensajeErrorGuardar);
                }
                // Modelo inválido: cada error se muestra junto a su campo y en el resumen de la vista
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el diagnóstico {IdDiagnostico}", id);
                ModelState.AddModelError(string.Empty, MensajeErrorGuardar);
            }

            return VistaFormulario(diagnostico);
        }

        // Página de reportes - aquí generamos los PDFs
        public IActionResult Reportes()
        {
            return View();
        }

        // Genera reporte completo de todos los diagnósticos
        public IActionResult GenerarReporteCompleto()
        {
            try
            {
                var diagnosticos = _repo.GetAll();
                var pdfBytes = _pdfGenerator.GenerarReporteDiagnosticos(diagnosticos);

                string nombreArchivo = $"Reporte_Diagnosticos_Completo_{HoraCostaRica.Ahora:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                return ErrorDeReporte(ex);
            }
        }

        // Reporte filtrado por fechas - lo pidió la doctora
        [HttpPost]
        public IActionResult GenerarReportePorFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            try
            {
                if (fechaInicio > fechaFin)
                {
                    TempData["ErrorMessage"] = "La fecha de inicio no puede ser mayor a la fecha fin";
                    return RedirectToAction(nameof(Reportes));
                }

                var diagnosticos = _repo.GetDiagnosticosPorRangoFechas(fechaInicio, fechaFin);

                if (!diagnosticos.Any())
                {
                    TempData["ErrorMessage"] = "No hay diagnósticos en el rango de fechas seleccionado";
                    return RedirectToAction(nameof(Reportes));
                }

                var pdfBytes = _pdfGenerator.GenerarReporteDiagnosticos(diagnosticos, fechaInicio, fechaFin);

                string nombreArchivo = $"Reporte_Diagnosticos_{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                return ErrorDeReporte(ex);
            }
        }

        // Reporte por paciente - búsqueda flexible por nombre
        [HttpPost]
        public IActionResult GenerarReportePorPaciente(string nombrePaciente)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(nombrePaciente))
                {
                    TempData["ErrorMessage"] = "Por favor, ingrese un nombre de paciente";
                    return RedirectToAction(nameof(Reportes));
                }

                var diagnosticos = _repo.GetDiagnosticosPorNombrePaciente(nombrePaciente);

                if (!diagnosticos.Any())
                {
                    TempData["ErrorMessage"] = $"No hay diagnósticos para el paciente '{nombrePaciente}'";
                    return RedirectToAction(nameof(Reportes));
                }

                var pdfBytes = _pdfGenerator.GenerarReporteDiagnosticos(diagnosticos);

                string nombreArchivo = $"Reporte_Diagnosticos_{nombrePaciente.Replace(" ", "_")}_{HoraCostaRica.Ahora:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                return ErrorDeReporte(ex);
            }
        }

        // Verifica si ya existe diagnóstico para una cita
        // Usado por JavaScript para prevenir duplicados
        [HttpPost]
        public IActionResult VerificarDiagnosticoExistente(int idCita)
        {
            try
            {
                bool existe = _repo.ExisteDiagnosticoParaCita(idCita);
                var diagnosticoExistente = _repo.GetByCitaId(idCita);

                return Json(new
                {
                    existe = existe,
                    diagnosticoId = diagnosticoExistente?.IdDiagnostico,
                    mensaje = existe ? "Ya existe un diagnóstico para esta cita" : "No existe diagnóstico"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al verificar si la cita {IdCita} ya tiene diagnóstico", idCita);
                return Json(new { error = "No se pudo verificar la cita. Intente nuevamente." });
            }
        }

        // ---------- auxiliares ----------

        // Vuelve a mostrar Create/Edit con los dropdowns recargados
        private IActionResult VistaFormulario(Diagnostico diagnostico)
        {
            ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
            ViewBag.Tratamientos = _repo.GetTratamientosActivos();
            return View(diagnostico);
        }

        private IActionResult ErrorDeReporte(Exception ex)
        {
            _logger.LogError(ex, "Error al generar un reporte de diagnósticos");
            TempData["ErrorMessage"] = MensajeErrorReporte;
            return RedirectToAction(nameof(Reportes));
        }
    }
}
