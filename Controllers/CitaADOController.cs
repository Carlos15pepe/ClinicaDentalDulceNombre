using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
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

                cita.Duracion_minutos ??= Cita.DuracionPorDefecto;
                ValidarAgenda(cita, validarFechaFutura: true);

                if (ModelState.IsValid)
                {
                    // sp_guardar_cita valida de nuevo, dentro de su transacción, la fecha, el horario
                    // y los bloqueos del doctor, y los traslapes del doctor y del paciente
                    var resultado = _repo.Guardar(cita, out _, out var motivoBloqueo);
                    if (resultado == ResultadoCita.Ok)
                    {
                        TempData["SuccessMessage"] = "Cita creada exitosamente.";
                        return RedirectToAction(nameof(Index));
                    }
                    ModelState.AddModelError("", ResultadoCitaMensajes.Mensaje(resultado, userRole == "Paciente", motivoBloqueo));
                }
                else
                {
                    _logger.LogWarning($"ModelState inválido en Create. Errores: {string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Create POST");
                ModelState.AddModelError("", "No se pudo crear la cita. Intente nuevamente.");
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

                // Los permisos se validan contra la cita guardada, no contra lo que llega en el
                // formulario: antes un paciente podía enviar su propio Paciente_id con el id de una
                // cita ajena y editarla
                var original = _repo.GetById(id);
                if (original == null)
                {
                    TempData["ErrorMessage"] = "Cita no encontrada.";
                    return RedirectToAction(nameof(Index));
                }

                if (userRole == "Paciente")
                {
                    if (original.Paciente_id != Convert.ToInt32(userId))
                    {
                        TempData["ErrorMessage"] = "No tiene permisos para editar esta cita.";
                        return RedirectToAction(nameof(Index));
                    }
                    // El paciente no puede pasar la cita a otro paciente
                    cita.Paciente_id = original.Paciente_id;
                }

                // Los pacientes no pueden marcar citas como completadas
                if (userRole == "Paciente" && cita.Estado == "completada")
                {
                    TempData["ErrorMessage"] = "Los pacientes no pueden marcar citas como completadas.";
                    return RedirectToAction(nameof(Edit), new { id = cita.Cita_id });
                }

                // Una cita vieja se puede editar (por ejemplo su estado); solo se valida la fecha si cambia
                ValidarAgenda(cita, validarFechaFutura: cita.Fecha_hora != original.Fecha_hora);

                if (ModelState.IsValid)
                {
                    // sp_actualizar_cita valida de nuevo la fecha, el horario, los bloqueos y los traslapes
                    var resultado = _repo.Actualizar(cita, out var motivoBloqueo);
                    if (resultado == ResultadoCita.Ok)
                    {
                        TempData["SuccessMessage"] = "Cita actualizada exitosamente.";
                        return RedirectToAction(nameof(Index));
                    }
                    ModelState.AddModelError("", ResultadoCitaMensajes.Mensaje(resultado, userRole == "Paciente", motivoBloqueo));
                }
                else
                {
                    _logger.LogWarning($"ModelState inválido en Edit. Errores: {string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en Edit POST");
                ModelState.AddModelError("", "No se pudo actualizar la cita. Intente nuevamente.");
            }

            RecargarViewBagsParaEdit(User.FindFirst(ClaimTypes.Role)?.Value);
            return View(cita);
        }

        // Reglas de la agenda que se pueden revisar antes de ir a la base (migración 007): duración
        // de la lista y, si corresponde, fecha no pasada (hora de Costa Rica; se acepta el minuto
        // actual porque el formulario no tiene segundos). Los traslapes los valida el procedimiento.
        private void ValidarAgenda(Cita cita, bool validarFechaFutura)
        {
            if (cita.Duracion_minutos is int duracion && !Cita.DuracionesPermitidas.Contains(duracion))
                ModelState.AddModelError(nameof(Cita.Duracion_minutos), ResultadoCitaMensajes.Mensaje(ResultadoCita.DuracionInvalida));

            var minutoActual = HoraCostaRica.Ahora;
            minutoActual = minutoActual.AddTicks(-(minutoActual.Ticks % TimeSpan.TicksPerMinute));
            if (validarFechaFutura && cita.Fecha_hora < minutoActual)
                ModelState.AddModelError(nameof(Cita.Fecha_hora), ResultadoCitaMensajes.Mensaje(ResultadoCita.FechaEnElPasado));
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

                var resultado = _repo.CambiarEstadoCita(id, estado, out var motivoBloqueo);
                if (resultado == ResultadoCita.Ok)
                {
                    TempData["SuccessMessage"] = $"Estado de cita cambiado a '{estado}' exitosamente.";
                }
                else if (resultado is ResultadoCita.TraslapeDoctor or ResultadoCita.TraslapePaciente or ResultadoCita.NoEncontrada
                         or ResultadoCita.FueraDeHorario or ResultadoCita.BloqueoDelDoctor or ResultadoCita.BloqueoDeLaClinica)
                {
                    // Reactivar una cita cuyo horario ya está ocupado, bloqueado o fuera del horario del doctor
                    TempData["ErrorMessage"] = ResultadoCitaMensajes.Mensaje(resultado, motivoBloqueo: motivoBloqueo);
                }
                else
                {
                    TempData["ErrorMessage"] = "Error al cambiar el estado de la cita.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en CambiarEstado");
                TempData["ErrorMessage"] = "Error al cambiar el estado de la cita.";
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