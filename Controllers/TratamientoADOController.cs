using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de tratamientos - Creado por Carlos Rodriguez
    //   Gestión completa del catálogo de tratamientos dentales
    //  Administración de servicios y procedimientos odontológicos
    // 
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    [Authorize(Roles = Roles.Personal)]
    public class TratamientoADOController : Controller
    {
        private readonly TratamientoADORepository _repo;

        // Inicializamos el repositorio para trabajar con tratamientos
        // El repo maneja todas las operaciones con la base de datos
        public TratamientoADOController(TratamientoADORepository repo)
        {
            _repo = repo;
        }

        // Página principal - lista todos los tratamientos disponibles
        // Agregar categorías y filtros por tipo de tratamiento
        public IActionResult Index()
        {
            var tratamientos = _repo.GetAll();
            return View(tratamientos);
        }

        // Formulario para crear nuevo tratamiento
        // Preparamos el formulario para definir un nuevo servicio dental
        public IActionResult Create()
        {
            return View();
        }

        // Procesa el formulario de creación
        // IMPORTANTE: El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Tratamiento tratamiento)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Insertamos en la base de datos
                    _repo.Insert(tratamiento);
                    TempData["SuccessMessage"] = "Tratamiento creado exitosamente";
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
                TempData["ErrorMessage"] = $"Error al crear el tratamiento: {ex.Message}";
            }

            return View(tratamiento);
        }

        // Formulario de edición - mostramos los datos actuales
        public IActionResult Edit(int id)
        {
            var tratamiento = _repo.GetById(id);
            if (tratamiento == null)
            {
                // Si no encontramos el tratamiento, mostramos error 404
                return NotFound();
            }

            return View(tratamiento);
        }

        // Procesa la edición del tratamiento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Tratamiento tratamiento)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Actualizamos en la base de datos
                    _repo.Update(tratamiento);
                    TempData["SuccessMessage"] = "Tratamiento actualizado exitosamente";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["ErrorMessage"] = "Por favor, corrija los errores del formulario.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al actualizar el tratamiento: " + ex.Message;
            }

            return View(tratamiento);
        }
    }
}