using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de diagnósticos - Creado por Carlos Rodriguez
    //   Versión inicial con CRUD básico
    //  Agregado manejo de imágenes y reportes PDF
    // 
    public class DiagnosticoADOController : Controller
    {
        private readonly DiagnosticoADORepository _repo;
        private readonly PdfGeneratorService _pdfGenerator;
        private readonly IWebHostEnvironment _webHostEnvironment;

        // Inicializamos las dependencias necesarias
        // El repo maneja la BD, el PDF service genera reportes y el host environment para archivos
        public DiagnosticoADOController(DiagnosticoADORepository repo, PdfGeneratorService pdfGenerator, IWebHostEnvironment webHostEnvironment)
        {
            _repo = repo;
            _pdfGenerator = pdfGenerator;
            _webHostEnvironment = webHostEnvironment;
        }

        // Página principal - lista todos los diagnósticos
        // TODO: Agregar paginación cuando haya muchos registros
        public IActionResult Index()
        {
            var diagnosticos = _repo.GetAll();
            return View(diagnosticos);
        }

        // Muestra los detalles de un diagnóstico específico
        
        public IActionResult Details(int id)
        {
            var diagnostico = _repo.GetById(id);
            if (diagnostico == null)
            {
                // Si no encontramos el diagnóstico, mostramos error 404
                return NotFound();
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
        public async Task<IActionResult> Create(Diagnostico diagnostico)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Primero verificamos que la cita exista
                    var cita = _repo.GetCitaById(diagnostico.IdCita);

                    if (cita == null)
                    {
                        TempData["ErrorMessage"] = "La cita seleccionada no existe.";
                        ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
                        ViewBag.Tratamientos = _repo.GetTratamientosActivos();
                        return View(diagnostico);
                    }

                    // Asignamos automáticamente paciente y doctor desde la cita
                    // Esto evita que el usuario pueda modificar estos datos
                    diagnostico.IdPaciente = cita.paciente_id;
                    diagnostico.IdDoctor = cita.doctor_id;
                    diagnostico.FechaDiagnostico = DateTime.Now;

                    // Verificamos que no exista ya un diagnóstico para esta cita
                    // Esto pasó una vez y causó problemas de duplicación
                    if (_repo.ExisteDiagnosticoParaCita(diagnostico.IdCita))
                    {
                        TempData["ErrorMessage"] = "Ya existe un diagnóstico para la cita seleccionada.";
                        ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
                        ViewBag.Tratamientos = _repo.GetTratamientosActivos();
                        return View(diagnostico);
                    }

                    // Manejo de imagen - solo si el usuario subió un archivo
                    if (diagnostico.ArchivoImagen != null && diagnostico.ArchivoImagen.Length > 0)
                    {
                        diagnostico.Imagen = await GuardarImagen(diagnostico.ArchivoImagen);
                    }

                    // Insertamos en la base de datos
                    int newId = _repo.Insert(diagnostico);

                    if (newId > 0)
                    {
                        TempData["SuccessMessage"] = "Diagnóstico creado exitosamente.";
                        return RedirectToAction(nameof(Index));
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Error al crear el diagnóstico en la base de datos.";
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Por favor, corrija los errores del formulario.";
                }
            }
            catch (Exception ex)
            {
                // Logeamos el error pero mostramos un mensaje genérico al usuario
                TempData["ErrorMessage"] = $"Error al crear el diagnóstico: {ex.Message}";
            }

            // Si llegamos aquí, algo salió mal - recargamos los dropdowns
            ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
            ViewBag.Tratamientos = _repo.GetTratamientosActivos();
            return View(diagnostico);
        }

        // Formulario de edición - mostramos los datos actuales
        public IActionResult Edit(int id)
        {
            var diagnostico = _repo.GetById(id);
            if (diagnostico == null)
            {
                return NotFound();
            }

            ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
            ViewBag.Tratamientos = _repo.GetTratamientosActivos();
            return View(diagnostico);
        }

        // Procesa la edición del diagnóstico
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Diagnostico diagnostico, bool eliminarImagen = false)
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

                    // Manejo de imágenes - el usuario puede eliminar o reemplazar
                    if (eliminarImagen && !string.IsNullOrEmpty(diagnosticoActual.Imagen))
                    {
                        EliminarImagen(diagnosticoActual.Imagen);
                        diagnostico.Imagen = null;
                    }
                    else if (diagnostico.ArchivoImagen != null && diagnostico.ArchivoImagen.Length > 0)
                    {
                        // Si sube nueva imagen, borramos la anterior
                        if (!string.IsNullOrEmpty(diagnosticoActual.Imagen))
                        {
                            EliminarImagen(diagnosticoActual.Imagen);
                        }

                        diagnostico.Imagen = await GuardarImagen(diagnostico.ArchivoImagen);
                    }
                    else
                    {
                        // Mantenemos la imagen actual
                        diagnostico.Imagen = diagnosticoActual.Imagen;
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
                    else
                    {
                        TempData["ErrorMessage"] = "Error al actualizar el diagnóstico.";
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Por favor, corrija los errores del formulario.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al actualizar el diagnóstico: " + ex.Message;
            }

            ViewBag.CitasCompletadas = _repo.GetCitasCompletadas();
            ViewBag.Tratamientos = _repo.GetTratamientosActivos();
            return View(diagnostico);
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

                string nombreArchivo = $"Reporte_Diagnosticos_Completo_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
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
                TempData["ErrorMessage"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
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

                string nombreArchivo = $"Reporte_Diagnosticos_{nombrePaciente.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction(nameof(Reportes));
            }
        }

        // Guarda imágenes en el servidor con validaciones de seguridad
        // IMPORTANTE: No modificar sin revisar las validaciones de archivos
        private async Task<string> GuardarImagen(IFormFile archivoImagen)
        {
            if (archivoImagen == null || archivoImagen.Length == 0)
            {
                return null;
            }

            try
            {
                // Solo permitimos imágenes - por seguridad
                var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };
                var extension = Path.GetExtension(archivoImagen.FileName).ToLowerInvariant();

                if (string.IsNullOrEmpty(extension) || !extensionesPermitidas.Contains(extension))
                {
                    throw new InvalidOperationException("Tipo de archivo no permitido. Use JPG, PNG, GIF o BMP.");
                }

                // Máximo 5MB - para no llenar el servidor
                if (archivoImagen.Length > 5 * 1024 * 1024)
                {
                    throw new InvalidOperationException("El archivo es demasiado grande. Tamaño máximo: 5MB.");
                }

                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "diagnosticos");

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Usamos GUID para evitar conflictos de nombres
                var nombreUnico = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, nombreUnico);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await archivoImagen.CopyToAsync(fileStream);
                }

                if (!System.IO.File.Exists(filePath))
                {
                    throw new InvalidOperationException("Error al guardar la imagen en el servidor.");
                }

                return $"/images/diagnosticos/{nombreUnico}";
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al guardar la imagen: {ex.Message}", ex);
            }
        }

        // Elimina imágenes del servidor
        // OJO: Verificamos que sea una ruta local por seguridad
        private void EliminarImagen(string rutaImagen)
        {
            if (string.IsNullOrEmpty(rutaImagen))
            {
                return;
            }

            try
            {
                // No eliminamos URLs externas por seguridad
                if (rutaImagen.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                // Solo eliminamos de nuestra carpeta de diagnósticos
                if (!rutaImagen.StartsWith("/images/diagnosticos/"))
                {
                    return;
                }

                var rutaRelativa = rutaImagen.TrimStart('~').TrimStart('/');
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, rutaRelativa);

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }
            catch (Exception ex)
            {
                // No queremos que falle todo por un error al eliminar una imagen
                Debug.WriteLine($"Error al eliminar imagen: {ex.Message}");
            }
        }

        // Endpoint para debug - usado durante el desarrollo
        [HttpPost]
        public IActionResult DebugCita(int idCita)
        {
            try
            {
                var cita = _repo.GetCitaById(idCita);
                if (cita != null)
                {
                    return Json(new
                    {
                        success = true,
                        pacienteId = cita.paciente_id,
                        doctorId = cita.doctor_id,
                        pacienteNombre = cita.paciente_nombre,
                        doctorNombre = cita.doctor_nombre
                    });
                }
                else
                {
                    return Json(new { success = false, message = "Cita no encontrada" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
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
                return Json(new { error = ex.Message });
            }
        }
    }
}