using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador secundario para gestión de citas - Creado por Carlos Rodriguez
    //  Versión inicial con CRUD básico 
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    [Authorize(Roles = Roles.Personal)]
    public class CitasController : Controller
    {
        private readonly CitaADORepository _repo;

        // Inicializamos el repositorio para acceder a los datos
        public CitasController(CitaADORepository repo)
        {
            _repo = repo;
        }

        // Página principal - muestra todas las citas del sistema
        public IActionResult Index()
        {
            var citas = _repo.GetAll();
            return View(citas);
        }

        // Formulario para crear nueva cita
        public IActionResult Create()
        {
            // Cargamos los datos para los dropdowns
            ViewBag.Pacientes = _repo.GetPacientesActivos();
            ViewBag.Doctores = _repo.GetDoctoresActivos();
            ViewBag.Estados = _repo.GetEstadosCita();
            return View();
        }

        // Procesa el formulario de creación de cita
        // El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Cita cita)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Verificamos que el doctor esté disponible en esa fecha y hora
                    if (!_repo.VerificarDisponibilidadDoctor(cita.Doctor_id, cita.Fecha_hora))
                    {
                        ModelState.AddModelError("", "El doctor no está disponible en la fecha y hora seleccionada.");
                        // Si hay error, recargamos los dropdowns
                        ViewBag.Pacientes = _repo.GetPacientesActivos();
                        ViewBag.Doctores = _repo.GetDoctoresActivos();
                        ViewBag.Estados = _repo.GetEstadosCita();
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
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al crear la cita: " + ex.Message;
            }

            // Si hay errores, recargamos los dropdowns
            ViewBag.Pacientes = _repo.GetPacientesActivos();
            ViewBag.Doctores = _repo.GetDoctoresActivos();
            ViewBag.Estados = _repo.GetEstadosCita();
            return View(cita);
        }

        // Formulario para editar una cita existente
        public IActionResult Edit(int id)
        {
            // Buscamos la cita en la base de datos
            var cita = _repo.GetById(id);
            if (cita == null)
            {
                return NotFound();
            }

            // Cargamos los datos para los dropdowns
            ViewBag.Pacientes = _repo.GetPacientesActivos();
            ViewBag.Doctores = _repo.GetDoctoresActivos();
            ViewBag.Estados = _repo.GetEstadosCita();
            return View(cita);
        }

        // Procesa la edición de la cita
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Cita cita)
        {
            // Verificamos que el ID de la URL coincida con el ID de la cita
            if (id != cita.Cita_id)
            {
                return NotFound();
            }

            try
            {
                if (ModelState.IsValid)
                {
                    // Verificamos disponibilidad del doctor, excluyendo la cita actual
                    if (!_repo.VerificarDisponibilidadDoctor(cita.Doctor_id, cita.Fecha_hora, cita.Cita_id))
                    {
                        ModelState.AddModelError("", "El doctor no está disponible en la fecha y hora seleccionada.");
                        ViewBag.Pacientes = _repo.GetPacientesActivos();
                        ViewBag.Doctores = _repo.GetDoctoresActivos();
                        ViewBag.Estados = _repo.GetEstadosCita();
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
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al actualizar la cita: " + ex.Message;
            }

            // Si hay errores, recargamos los dropdowns
            ViewBag.Pacientes = _repo.GetPacientesActivos();
            ViewBag.Doctores = _repo.GetDoctoresActivos();
            ViewBag.Estados = _repo.GetEstadosCita();
            return View(cita);
        }

        // Cambia el estado de una cita (programada, confirmada, completada, cancelada)
        [HttpPost]
        public IActionResult CambiarEstado(int id, string estado)
        {
            try
            {
                if (_repo.CambiarEstado(id, estado))
                {
                    TempData["SuccessMessage"] = $"Cita {estado} exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error al cambiar el estado de la cita.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al cambiar el estado de la cita: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // Página para generar reportes de citas
        public IActionResult Reportes()
        {
            ViewBag.Estados = _repo.GetEstadosCita();
            return View();
        }
    }
}