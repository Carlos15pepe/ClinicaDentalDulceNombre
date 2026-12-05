using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de pacientes - Creado por Carlos Rodriguez
    //   Aquí manejamos todo lo relacionado con los pacientes
    //   Versión inicial con CRUD básico
   
    // Solo personal de la clínica (Doctor/Administrador); un Paciente recibe Acceso denegado
    [Authorize(Roles = Roles.Personal)]
    public class PacienteADOController : Controller
    {
        private readonly PacienteADORepository _repo;
        private readonly ILogger<PacienteADOController> _logger;
        private readonly DiagnosticoADORepository _diagnosticos;
        private readonly OdontogramaADORepository _odontogramas;

        // Inicializamos el repositorio para trabajar con pacientes
        // El repo maneja todas las operaciones con la base de datos
        public PacienteADOController(PacienteADORepository repo, ILogger<PacienteADOController> logger,
            DiagnosticoADORepository diagnosticos, OdontogramaADORepository odontogramas)
        {
            _repo = repo;
            _logger = logger;
            _diagnosticos = diagnosticos;
            _odontogramas = odontogramas;
        }

        // Página principal - lista todos los pacientes
        // Agregar búsqueda y filtros cuando haya muchos registros
        public IActionResult Index()
        {
            var pacientes = _repo.GetAll();
            return View(pacientes);
        }

        // Ficha del paciente: datos, diagnósticos con su odontograma y el último odontograma
        public IActionResult Details(int id)
        {
            var paciente = _repo.GetById(id);
            if (paciente == null)
            {
                return NotFound();
            }

            var ficha = new PacienteFichaVistaModelo { Paciente = paciente };
            try
            {
                ficha.Diagnosticos = _diagnosticos.GetDiagnosticosPorPaciente(id);
                var odontogramas = _odontogramas.ListarPorPaciente(id);
                ficha.OdontogramaPorDiagnostico = odontogramas.ToDictionary(o => o.IdDiagnostico);
                if (odontogramas.Count > 0)
                    ficha.UltimoOdontograma = _odontogramas.ObtenerPorId(odontogramas[0].IdOdontograma);
            }
            catch (Exception ex)
            {
                // Los datos personales se muestran aunque falle el historial
                _logger.LogError(ex, "Error al cargar el historial del paciente {Id}", id);
                ficha.ErrorAlCargarHistorial = true;
            }

            return View(ficha);
        }

        // Formulario para crear nuevo paciente
        // Cargamos la lista de roles disponibles para asignar
        public IActionResult Create()
        {
            ViewBag.Roles = _repo.GetRoles();
            return View();
        }

        // Procesa el formulario de creación
        // IMPORTANTE: El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Paciente paciente)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Insertamos en la base de datos y revisamos la respuesta del SP
                    var resultado = _repo.Insert(paciente);
                    if (resultado == ResultadoPaciente.Exito)
                    {
                        TempData["SuccessMessage"] = "Paciente creado exitosamente";
                        return RedirectToAction(nameof(Index));
                    }

                    AgregarErrorDeResultado(resultado, "Error al crear el paciente. Intente nuevamente.");
                }
                // Si el modelo no es válido no hace falta mensaje extra: la vista muestra cada
                // error junto a su campo (asp-validation-for). Antes se usaba TempData, pero esta
                // vista no lo muestra y el mensaje aparecía después en otra página.
            }
            catch (Exception ex)
            {
                // La excepción completa va al log; al usuario, solo un mensaje genérico
                // (ex.Message puede traer detalles técnicos o datos de la BD).
                // Va a ModelState porque se devuelve la vista (no hay redirección) y la vista
                // solo muestra el resumen de validación, no TempData.
                _logger.LogError(ex, "Error al crear un paciente");
                ModelState.AddModelError(string.Empty, "Error al crear el paciente. Intente nuevamente o contacte al administrador.");
            }

            // Si llegamos aquí, algo salió mal - recargamos los roles
            ViewBag.Roles = _repo.GetRoles();
            return View(paciente);
        }

        // Formulario de edición - mostramos los datos actuales
        public IActionResult Edit(int id)
        {
            var paciente = _repo.GetById(id);
            if (paciente == null)
            {
                // Si no encontramos el paciente, mostramos error 404
                return NotFound();
            }

            ViewBag.Roles = _repo.GetRoles();
            return View(paciente);
        }

        // Procesa la edición del paciente
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Paciente paciente)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Actualizamos en la base de datos y revisamos la respuesta del SP
                    var resultado = _repo.Update(paciente);
                    if (resultado == ResultadoPaciente.Exito)
                    {
                        TempData["SuccessMessage"] = "Paciente actualizado exitosamente";
                        return RedirectToAction(nameof(Index));
                    }

                    AgregarErrorDeResultado(resultado, "Error al actualizar el paciente. Intente nuevamente.");
                }
                // Modelo inválido: los errores ya se muestran junto a cada campo (ver Create)
            }
            catch (Exception ex)
            {
                // La excepción completa va al log; al usuario, solo un mensaje genérico
                _logger.LogError(ex, "Error al actualizar el paciente {Id}", paciente.Paciente_id);
                ModelState.AddModelError(string.Empty, "Error al actualizar el paciente. Intente nuevamente o contacte al administrador.");
            }

            ViewBag.Roles = _repo.GetRoles();
            return View(paciente);
        }

        // Traduce el código de respuesta del SP a un error visible en el formulario
        // (los errores de campo se muestran junto al campo; los generales en el resumen de validación)
        private void AgregarErrorDeResultado(ResultadoPaciente resultado, string mensajeGenerico)
        {
            switch (resultado)
            {
                case ResultadoPaciente.CedulaDuplicada:
                    ModelState.AddModelError(nameof(Paciente.Cedula), "Ya existe un paciente registrado con esa cédula.");
                    break;
                case ResultadoPaciente.EmailDuplicado:
                    ModelState.AddModelError(nameof(Paciente.Email), "Ya existe un paciente registrado con ese email.");
                    break;
                case ResultadoPaciente.NoEncontrado:
                    ModelState.AddModelError(string.Empty, "El paciente no existe o fue eliminado.");
                    break;
                default:
                    ModelState.AddModelError(string.Empty, mensajeGenerico);
                    break;
            }
        }
    }
}