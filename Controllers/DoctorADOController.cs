using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de doctores - Creado por Carlos Rodriguez
    //   Versión inicial con CRUD básico
    //  Gestión completa del personal médico
    // 
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    [Authorize(Roles = Roles.Personal)]
    public class DoctorADOController : Controller
    {
        private readonly DoctorADORepository _repo;

        // Inicializamos el repositorio para trabajar con doctores
        // El repo maneja todas las operaciones con la base de datos
        public DoctorADOController(DoctorADORepository repo)
        {
            _repo = repo;
        }

        // Página principal - lista todos los doctores
        // Agregar filtros por especialidad cuando crezca el equipo
        public IActionResult Index()
        {
            var doctores = _repo.GetAll();
            return View(doctores);
        }

        // Formulario para crear nuevo doctor
        // Preparamos el rol automáticamente para simplificar el proceso
        public IActionResult Create()
        {
            // Buscamos automáticamente el ID del rol "Doctor"
            var rolDoctorId = _repo.GetRolDoctorId();

            if (rolDoctorId == 0)
            {
                // Si no encontramos el rol, mostramos error
                TempData["ErrorMessage"] = "No se pudo determinar el rol de Doctor. Contacte al administrador.";
                return RedirectToAction(nameof(Index));
            }

            // Preparamos el modelo con valores por defecto
            var model = new Doctor
            {
                Rol_id = rolDoctorId,
                Activo = true
            };

            return View(model);
        }

        // Procesa el formulario de creación
        // IMPORTANTE: El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Doctor doctor)
        {
            try
            {
                // Forzamos que el rol sea siempre Doctor
                var rolDoctorId = _repo.GetRolDoctorId();
                if (rolDoctorId > 0)
                {
                    doctor.Rol_id = rolDoctorId;
                }

                if (ModelState.IsValid)
                {
                    // Insertamos en la base de datos
                    _repo.Insert(doctor);
                    TempData["SuccessMessage"] = "Doctor creado exitosamente";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["ErrorMessage"] = "Por favor, corrija los errores del formulario.";
                }
            }
            catch (Exception ex)
            {
                // Logeamos el error pero mostramos un mensaje genérico al usuario
                TempData["ErrorMessage"] = $"Error al crear el doctor: {ex.Message}";
            }

            return View(doctor);
        }

        // Formulario de edición - mostramos los datos actuales
        public IActionResult Edit(int id)
        {
            var doctor = _repo.GetById(id);
            if (doctor == null)
            {
                // Si no encontramos el doctor, mostramos error 404
                return NotFound();
            }

            return View(doctor);
        }

        // Procesa la edición del doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Doctor doctor)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Actualizamos en la base de datos
                    _repo.Update(doctor);
                    TempData["SuccessMessage"] = "Doctor actualizado exitosamente";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["ErrorMessage"] = "Por favor, corrija los errores del formulario.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al actualizar el doctor: " + ex.Message;
            }

            return View(doctor);
        }
    }
}
