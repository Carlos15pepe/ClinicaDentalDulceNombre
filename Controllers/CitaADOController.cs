using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador principal para gestionar citas dentales - Creado por Carlos Rodriguez
    //  Versión inicial con CRUD básico 
    //  Agregado sistema de permisos por rol 
    //  Agregado reportes PDF y mejoras de seguridad
    [Authorize] // Requiere que el usuario esté logueado para usar este controlador
    public class CitaADOController : Controller
    {
        private readonly CitaADORepository _repo;
        private readonly ILogger<CitaADOController> _logger;
        private readonly PdfGeneratorService _pdfGenerator;

        // Inicializamos las dependencias necesarias
        public CitaADOController(CitaADORepository repo,
                               ILogger<CitaADOController> logger,
                               PdfGeneratorService pdfGenerator)
        {
            _repo = repo;
            _logger = logger;
            _pdfGenerator = pdfGenerator;
        }

        // Página principal - muestra las citas según el rol del usuario
        public IActionResult Index(string vista = "")
        {
            try
            {
                // Obtenemos la información del usuario logueado
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
                var userName = User.FindFirst(ClaimTypes.Name)?.Value;

                _logger.LogInformation("Usuario autenticado - ID: {Id}, Rol: {Rol}", userId, userRole);

                // Si no hay usuario ID, algo salió mal con la autenticación
                if (string.IsNullOrEmpty(userId))
                {
                    TempData["ErrorMessage"] = "Usuario no autenticado correctamente";
                    return RedirectToAction("Login", "Auth");
                }

                List<Cita> citas;
                string tituloVista;
                string tipoVista;

                // Lógica diferente según el rol del usuario
                if (userRole == "Paciente")
                {
                    // Los pacientes solo ven sus propias citas
                    var pacienteId = Convert.ToInt32(userId);
                    citas = _repo.GetCitasPorPaciente(pacienteId);
                    tituloVista = "Mis Citas";
                    tipoVista = "miscitas";
                    ViewBag.NombrePaciente = userName;
                    ViewBag.EsPaciente = true;

                    _logger.LogInformation("Paciente {Id}: {Cantidad} citas encontradas", pacienteId, citas.Count);
                }
                else if (userRole == "Doctor")
                {
                    var doctorId = Convert.ToInt32(userId);

                    // Los doctores pueden ver solo sus citas o todas
                    if (vista?.ToLower() == "miscitas")
                    {
                        citas = _repo.GetCitasPorDoctor(doctorId);
                        tituloVista = "Mis Citas Asignadas";
                        tipoVista = "miscitas";
                        ViewBag.NombreDoctor = userName;
                        ViewBag.EsPaciente = false;
                        _logger.LogInformation("Doctor {Id} - Modo 'Mis Citas': {Cantidad} citas encontradas", userId, citas.Count);
                    }
                    else
                    {
                        citas = _repo.GetAll();
                        tituloVista = "Gestión de Citas";
                        tipoVista = "todas";
                        ViewBag.EsPaciente = false;
                        _logger.LogInformation("Doctor {Id} - Modo 'Gestión': {Cantidad} citas encontradas", userId, citas.Count);
                    }
                }
                else
                {
                    // Administradores ven todo
                    citas = _repo.GetAll();
                    tituloVista = "Gestión de Citas";
                    tipoVista = "todas";
                    ViewBag.EsPaciente = false;
                    _logger.LogInformation($"Administrador - {citas.Count} citas encontradas");
                }

                ViewBag.TituloVista = tituloVista;
                ViewBag.TipoVista = tipoVista;

                return View(citas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Index");
                TempData["ErrorMessage"] = "Error al cargar las citas. Por favor, intente nuevamente.";
                return View(new List<Cita>());
            }
        }

        // Formulario para crear nueva cita
        public IActionResult Create()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var userName = User.FindFirst(ClaimTypes.Name)?.Value;
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

                // Cargamos los datos para los dropdowns
                ViewBag.Doctores = _repo.GetDoctoresActivos();
                ViewBag.Estados = _repo.GetEstadosCita();
                ViewBag.UserRole = userRole;

                // Comportamiento diferente para pacientes
                if (userRole == "Paciente")
                {
                    var pacienteId = Convert.ToInt32(userId);

                    // Los pacientes solo pueden crear citas para sí mismos
                    var pacienteActual = new List<dynamic>
                    {
                        new
                        {
                            paciente_id = pacienteId,
                            nombre = userName,
                            email = userEmail ?? "",
                            telefono = ""
                        }
                    };

                    ViewBag.Pacientes = pacienteActual;

                    // Los pacientes siempre crean citas con estado "programada"
                    var model = new Cita
                    {
                        Paciente_id = pacienteId,
                        Estado = "programada"
                    };

                    _logger.LogInformation("Paciente {Id} creando cita - Estado predefinido: programada", pacienteId);
                    return View(model);
                }
                else
                {
                    // Doctores y admin pueden seleccionar cualquier paciente
                    ViewBag.Pacientes = _repo.GetPacientesActivos();
                    return View();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Create GET");
                TempData["ErrorMessage"] = "Error al cargar el formulario de creación";
                return RedirectToAction(nameof(Index));
            }
        }

        // Procesa el formulario de creación
        // El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Cita cita)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Medidas de seguridad para pacientes
                if (userRole == "Paciente")
                {
                    // Forzamos que la cita sea para el paciente autenticado
                    cita.Paciente_id = Convert.ToInt32(userId);
                    // Los pacientes siempre crean citas como "programada"
                    cita.Estado = "programada";

                    _logger.LogInformation($"Paciente creando cita - ID: {userId}, Estado forzado: programada");
                }

                // Estado por defecto si está vacío
                if (string.IsNullOrEmpty(cita.Estado))
                {
                    cita.Estado = "programada";
                }

                if (ModelState.IsValid)
                {
                    // Verificamos que el doctor esté disponible
                    if (!_repo.VerificarDisponibilidadDoctor(cita.Doctor_id, cita.Fecha_hora))
                    {
                        ModelState.AddModelError("", "El doctor no está disponible en la fecha y hora seleccionada.");
                        RecargarViewBags(userRole);
                        return View(cita);
                    }

                    // Insertamos en la base de datos
                    int newId = _repo.Insert(cita);
                    if (newId > 0)
                    {
                        TempData["SuccessMessage"] = "Cita creada exitosamente.";
                        return RedirectToAction(nameof(Index));
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Error al crear la cita.";
                    }
                }
                else
                {
                    _logger.LogWarning($"ModelState inválido en Create. Errores: {string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Create POST");
                TempData["ErrorMessage"] = "Error al crear la cita: " + ex.Message;
            }

            // Si hay errores, recargamos el formulario
            RecargarViewBags(User.FindFirst(ClaimTypes.Role)?.Value);
            return View(cita);
        }

        // Método auxiliar para recargar los dropdowns del formulario
        private void RecargarViewBags(string userRole)
        {
            ViewBag.Doctores = _repo.GetDoctoresActivos();
            ViewBag.Estados = _repo.GetEstadosCita();
            ViewBag.UserRole = userRole;

            if (userRole == "Paciente")
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userName = User.FindFirst(ClaimTypes.Name)?.Value;
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

                var pacienteActual = new List<dynamic>
                {
                    new
                    {
                        paciente_id = Convert.ToInt32(userId),
                        nombre = userName,
                        email = userEmail ?? "",
                        telefono = ""
                    }
                };

                ViewBag.Pacientes = pacienteActual;
            }
            else
            {
                ViewBag.Pacientes = _repo.GetPacientesActivos();
            }
        }

        // Formulario para editar una cita existente
        public IActionResult Edit(int id)
        {
            try
            {
                // Buscamos la cita en la base de datos
                var cita = _repo.GetById(id);
                if (cita == null)
                {
                    TempData["ErrorMessage"] = "Cita no encontrada.";
                    return RedirectToAction(nameof(Index));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Los pacientes solo pueden editar sus propias citas
                if (userRole == "Paciente" && cita.Paciente_id != Convert.ToInt32(userId))
                {
                    TempData["ErrorMessage"] = "No tiene permisos para editar esta cita.";
                    return RedirectToAction(nameof(Index));
                }

                // Cargamos los datos para los dropdowns
                ViewBag.Pacientes = _repo.GetPacientesActivos();
                ViewBag.Doctores = _repo.GetDoctoresActivos();
                ViewBag.Estados = _repo.GetEstadosCita();
                ViewBag.UserRole = userRole;

                return View(cita);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Edit GET");
                TempData["ErrorMessage"] = "Error al cargar la cita para editar.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Procesa la edición de la cita
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Cita cita)
        {
            if (id != cita.Cita_id)
            {
                TempData["ErrorMessage"] = "ID de cita no válido.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Validamos permisos
                if (userRole == "Paciente" && cita.Paciente_id != Convert.ToInt32(userId))
                {
                    TempData["ErrorMessage"] = "No tiene permisos para editar esta cita.";
                    return RedirectToAction(nameof(Index));
                }

                // Los pacientes no pueden marcar citas como completadas
                if (userRole == "Paciente" && cita.Estado == "completada")
                {
                    TempData["ErrorMessage"] = "Los pacientes no pueden marcar citas como completadas.";
                    return RedirectToAction(nameof(Edit), new { id = cita.Cita_id });
                }

                if (ModelState.IsValid)
                {
                    // Verificamos disponibilidad del doctor (excluyendo esta cita)
                    if (!_repo.VerificarDisponibilidadDoctor(cita.Doctor_id, cita.Fecha_hora, cita.Cita_id))
                    {
                        ModelState.AddModelError("", "El doctor no está disponible en la fecha y hora seleccionada.");
                        RecargarViewBagsParaEdit(userRole);
                        return View(cita);
                    }

                    // Actualizamos en la base de datos
                    if (_repo.Update(cita))
                    {
                        TempData["SuccessMessage"] = "Cita actualizada exitosamente.";
                        return RedirectToAction(nameof(Index));
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Error al actualizar la cita.";
                    }
                }
                else
                {
                    _logger.LogWarning($"ModelState inválido en Edit. Errores: {string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Edit POST");
                TempData["ErrorMessage"] = "Error al actualizar la cita: " + ex.Message;
            }

            RecargarViewBagsParaEdit(User.FindFirst(ClaimTypes.Role)?.Value);
            return View(cita);
        }

        // Método auxiliar para recargar dropdowns en edición
        private void RecargarViewBagsParaEdit(string userRole)
        {
            ViewBag.Pacientes = _repo.GetPacientesActivos();
            ViewBag.Doctores = _repo.GetDoctoresActivos();
            ViewBag.Estados = _repo.GetEstadosCita();
            ViewBag.UserRole = userRole;
        }

        // Cancela una cita
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancelar(int id)
        {
            try
            {
                var cita = _repo.GetById(id);
                if (cita == null)
                {
                    TempData["ErrorMessage"] = "Cita no encontrada.";
                    return RedirectToAction(nameof(Index));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Los pacientes solo pueden cancelar sus propias citas
                if (userRole == "Paciente" && cita.Paciente_id != Convert.ToInt32(userId))
                {
                    TempData["ErrorMessage"] = "No tiene permisos para cancelar esta cita.";
                    return RedirectToAction(nameof(Index));
                }

                if (_repo.CambiarEstado(id, "cancelada"))
                {
                    TempData["SuccessMessage"] = "Cita cancelada exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error al cancelar la cita.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Cancelar");
                TempData["ErrorMessage"] = "Error al cancelar la cita: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // Cambia el estado de una cita (solo para doctores)
        [HttpPost]
        public IActionResult CambiarEstado(int id, string estado)
        {
            try
            {
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Los pacientes no pueden usar este método
                if (userRole == "Paciente")
                {
                    TempData["ErrorMessage"] = "No tiene permisos para cambiar el estado de las citas. Use la opción 'Cancelar'.";
                    return RedirectToAction(nameof(Index));
                }

                if (_repo.CambiarEstado(id, estado))
                {
                    TempData["SuccessMessage"] = $"Estado de cita cambiado a '{estado}' exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error al cambiar el estado de la cita.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en CambiarEstado");
                TempData["ErrorMessage"] = "Error al cambiar el estado de la cita: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // Página de reportes (solo para doctores)
        public IActionResult Reportes()
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            // Los pacientes no pueden ver reportes
            if (userRole == "Paciente")
            {
                TempData["ErrorMessage"] = "No tiene permisos para acceder a los reportes.";
                return RedirectToAction(nameof(Index));
            }

            // Calculamos estadísticas para mostrar en la página
            var todasLasCitas = _repo.GetAll();
            ViewBag.TotalCitas = todasLasCitas.Count;
            ViewBag.CitasProgramadas = todasLasCitas.Count(c => c.Estado?.ToLower() == "programada");
            ViewBag.CitasCompletadas = todasLasCitas.Count(c => c.Estado?.ToLower() == "completada");
            ViewBag.CitasCanceladas = todasLasCitas.Count(c => c.Estado?.ToLower() == "cancelada");

            ViewBag.Estados = _repo.GetEstadosCita();
            return View();
        }

        // Genera reporte PDF completo de todas las citas
        public IActionResult GenerarReporteCompleto()
        {
            try
            {
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (userRole == "Paciente")
                {
                    TempData["ErrorMessage"] = "No tiene permisos para generar reportes.";
                    return RedirectToAction(nameof(Index));
                }

                var todasLasCitas = _repo.GetAll();
                var pdfBytes = _pdfGenerator.GenerarReporteCitas(todasLasCitas);

                return File(pdfBytes, "application/pdf", "ReporteCompletoCitas.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar reporte completo");
                TempData["ErrorMessage"] = "Error al generar el reporte completo.";
                return RedirectToAction(nameof(Reportes));
            }
        }

        // Genera reporte PDF filtrado por fechas
        [HttpPost]
        public IActionResult GenerarReportePorFechas(DateTime fechaInicio, DateTime fechaFin)
        {
            try
            {
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (userRole == "Paciente")
                {
                    TempData["ErrorMessage"] = "No tiene permisos para generar reportes.";
                    return RedirectToAction(nameof(Index));
                }

                if (fechaFin < fechaInicio)
                {
                    TempData["ErrorMessage"] = "La fecha fin no puede ser menor que la fecha inicio.";
                    return RedirectToAction(nameof(Reportes));
                }

                var citasFiltradas = _repo.GetCitasPorRangoFechas(fechaInicio, fechaFin);

                if (citasFiltradas.Count == 0)
                {
                    TempData["ErrorMessage"] = "No se encontraron citas en el rango de fechas especificado.";
                    return RedirectToAction(nameof(Reportes));
                }

                var pdfBytes = _pdfGenerator.GenerarReporteCitas(citasFiltradas, fechaInicio, fechaFin);

                return File(pdfBytes, "application/pdf", $"ReporteCitas_{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar reporte por fechas");
                TempData["ErrorMessage"] = "Error al generar el reporte por fechas.";
                return RedirectToAction(nameof(Reportes));
            }
        }

        // Genera reporte PDF filtrado por estado
        [HttpPost]
        public IActionResult GenerarReportePorEstado(string estado)
        {
            try
            {
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (userRole == "Paciente")
                {
                    TempData["ErrorMessage"] = "No tiene permisos para generar reportes.";
                    return RedirectToAction(nameof(Index));
                }

                if (string.IsNullOrEmpty(estado))
                {
                    TempData["ErrorMessage"] = "Debe seleccionar un estado para generar el reporte.";
                    return RedirectToAction(nameof(Reportes));
                }

                var citasFiltradas = _repo.GetCitasPorEstado(estado);

                if (citasFiltradas.Count == 0)
                {
                    TempData["ErrorMessage"] = $"No se encontraron citas con estado '{estado}'.";
                    return RedirectToAction(nameof(Reportes));
                }

                var pdfBytes = _pdfGenerator.GenerarReporteCitas(citasFiltradas);

                return File(pdfBytes, "application/pdf", $"ReporteCitas_{estado}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar reporte por estado");
                TempData["ErrorMessage"] = "Error al generar el reporte por estado.";
                return RedirectToAction(nameof(Reportes));
            }
        }
    }
}