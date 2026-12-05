using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de roles - Creado por Carlos Rodriguez
    //   Gestión completa de roles y permisos del sistema
    //  Administración de accesos y seguridad
    // 
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    [Authorize(Roles = Roles.Personal)]
    public class RolADOController : Controller
    {
        private readonly RolADORepository _repo;

        // Inicializamos el repositorio para trabajar con roles
        // El repo maneja todas las operaciones con la base de datos
        public RolADOController(RolADORepository repo)
        {
            _repo = repo;
        }

        // Página principal - lista todos los roles del sistema
        // Agregar gestión de permisos específicos por rol
        public IActionResult Index()
        {
            var roles = _repo.GetAll();
            return View(roles);
        }

        // Formulario para crear nuevo rol
        // Preparamos el formulario para definir un nuevo perfil de acceso
        public IActionResult Create()
        {
            return View();
        }

        // Procesa el formulario de creación
        // IMPORTANTE: El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Rol rol)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Insertamos en la base de datos
                    _repo.Insert(rol);
                    TempData["SuccessMessage"] = "Rol creado exitosamente";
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
                TempData["ErrorMessage"] = $"Error al crear el rol: {ex.Message}";
            }

            return View(rol);
        }

        // Formulario de edición - mostramos los datos actuales
        public IActionResult Edit(int id)
        {
            var rol = _repo.GetById(id);
            if (rol == null)
            {
                // Si no encontramos el rol, mostramos error 404
                return NotFound();
            }

            return View(rol);
        }

        // Procesa la edición del rol
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Rol rol)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Actualizamos en la base de datos
                    _repo.Update(rol);
                    TempData["SuccessMessage"] = "Rol actualizado exitosamente";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["ErrorMessage"] = "Por favor, corrija los errores del formulario.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error al actualizar el rol: " + ex.Message;
            }

            return View(rol);
        }
    }
}