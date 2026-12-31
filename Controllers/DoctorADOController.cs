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
        private readonly HorarioDoctorADORepository _horarios;
        private readonly BloqueoDoctorADORepository _bloqueos;

        // Inicializamos el repositorio para trabajar con doctores
        // El repo maneja todas las operaciones con la base de datos
        public DoctorADOController(DoctorADORepository repo, HorarioDoctorADORepository horarios, BloqueoDoctorADORepository bloqueos)
        {
            _repo = repo;
            _horarios = horarios;
            _bloqueos = bloqueos;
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

        // ---------- Horario de atención (migraciones 008 y 009) ----------
        // Solo el administrador y el propio doctor; la bitácora la escribe el repositorio

        // Franjas de la semana y formulario para agregar
        public IActionResult Horario(int id)
        {
            if (!User.PuedeGestionarHorario(id))
                return Forbid(); // la cookie redirige a /Home/AccessDenied

            return VistaHorario(id, new HorarioFormulario());
        }

        // Agrega una franja
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Horario(int id, HorarioFormulario formulario)
        {
            if (!User.PuedeGestionarHorario(id))
                return Forbid();

            // Día u horas vacíos o con formato inválido: un solo mensaje en español
            var resultado = ResultadoHorario.DatosInvalidos;
            if (ModelState.IsValid)
            {
                resultado = _horarios.Guardar(new HorarioDoctor
                {
                    Doctor_id = id,
                    Dia_semana = formulario.Dia!.Value,
                    Hora_inicio = formulario.HoraInicio!.Value,
                    Hora_fin = formulario.HoraFin!.Value
                }, out _);
            }

            if (resultado == ResultadoHorario.Ok)
            {
                TempData["SuccessMessage"] = "Franja agregada correctamente.";
                return RedirectToAction(nameof(Horario), new { id });
            }

            ModelState.Clear();
            ModelState.AddModelError(string.Empty, ResultadoHorarioMensajes.Mensaje(resultado));
            return VistaHorario(id, formulario);
        }

        // Elimina una franja del doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarHorario(int id, int idHorario)
        {
            if (!User.PuedeGestionarHorario(id))
                return Forbid();

            // La franja debe ser de este doctor: idHorario viene del formulario y se puede alterar
            var resultado = _horarios.ListarPorDoctor(id).Any(f => f.Horario_id == idHorario)
                ? _horarios.Eliminar(idHorario)
                : ResultadoHorario.NoEncontrada;

            if (resultado == ResultadoHorario.Ok)
                TempData["SuccessMessage"] = "Franja eliminada correctamente.";
            else
                TempData["ErrorMessage"] = ResultadoHorarioMensajes.Mensaje(resultado);

            return RedirectToAction(nameof(Horario), new { id });
        }

        private IActionResult VistaHorario(int id, HorarioFormulario formulario)
        {
            var doctor = _repo.GetById(id);
            if (doctor == null)
            {
                TempData["ErrorMessage"] = ResultadoHorarioMensajes.Mensaje(ResultadoHorario.DoctorNoDisponible);
                return RedirectToAction(nameof(Index));
            }

            return View(nameof(Horario), new HorarioDoctorViewModel
            {
                Doctor = doctor,
                Franjas = _horarios.ListarPorDoctor(id),
                Formulario = formulario
            });
        }

        // ---------- Bloqueos de agenda (migraciones 008 y 010) ----------
        // Los del doctor: el administrador y el propio doctor. Los de toda la clínica: el doctor los ve,
        // pero solo el administrador los crea o elimina. La bitácora la escribe el repositorio

        // Bloqueos del doctor y de la clínica, y formulario para agregar.
        // nuevo = id del bloqueo recién guardado, para avisar qué citas quedaron dentro
        public IActionResult Bloqueos(int id, int? nuevo = null)
        {
            if (!User.PuedeGestionarHorario(id))
                return Forbid();

            return VistaBloqueos(id, new BloqueoFormulario(), nuevo);
        }

        // Agrega un bloqueo del doctor o, si lo pide el administrador, de toda la clínica
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Bloqueos(int id, BloqueoFormulario formulario)
        {
            if (!User.PuedeGestionarHorario(id) || (formulario.TodaLaClinica && !User.IsInRole(Roles.Administrador)))
                return Forbid();

            // Fechas vacías o con formato inválido: un solo mensaje en español
            var resultado = ResultadoBloqueo.FechasInvalidas;
            var idBloqueo = 0;
            if (ModelState.IsValid)
            {
                resultado = _bloqueos.Guardar(new BloqueoDoctor
                {
                    Doctor_id = formulario.TodaLaClinica ? null : id,
                    Fecha_hora_inicio = formulario.Inicio!.Value,
                    Fecha_hora_fin = formulario.Fin!.Value,
                    Motivo = formulario.Motivo
                }, out idBloqueo);
            }

            if (resultado == ResultadoBloqueo.Ok)
            {
                TempData["SuccessMessage"] = formulario.TodaLaClinica
                    ? "Bloqueo de toda la clínica agregado correctamente."
                    : "Bloqueo agregado correctamente.";
                return RedirectToAction(nameof(Bloqueos), new { id, nuevo = idBloqueo });
            }

            ModelState.Clear();
            ModelState.AddModelError(string.Empty, ResultadoBloqueoMensajes.Mensaje(resultado, formulario.TodaLaClinica));
            return VistaBloqueos(id, formulario);
        }

        // Elimina un bloqueo del doctor o, si lo pide el administrador, de toda la clínica
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarBloqueo(int id, int idBloqueo)
        {
            if (!User.PuedeGestionarHorario(id))
                return Forbid();

            // La lista solo trae los de este doctor y los de la clínica: idBloqueo se puede alterar
            var bloqueo = _bloqueos.ListarPorDoctor(id).FirstOrDefault(b => b.Bloqueo_id == idBloqueo);
            if (bloqueo is { EsDeTodaLaClinica: true } && !User.IsInRole(Roles.Administrador))
                return Forbid();

            var resultado = bloqueo is null ? ResultadoBloqueo.NoEncontrado : _bloqueos.Eliminar(idBloqueo);
            if (resultado == ResultadoBloqueo.Ok)
                TempData["SuccessMessage"] = "Bloqueo eliminado correctamente.";
            else
                TempData["ErrorMessage"] = ResultadoBloqueoMensajes.Mensaje(resultado);

            return RedirectToAction(nameof(Bloqueos), new { id });
        }

        private IActionResult VistaBloqueos(int id, BloqueoFormulario formulario, int? nuevo = null)
        {
            var doctor = _repo.GetById(id);
            if (doctor == null)
            {
                TempData["ErrorMessage"] = ResultadoBloqueoMensajes.Mensaje(ResultadoBloqueo.DoctorNoDisponible);
                return RedirectToAction(nameof(Index));
            }

            // El aviso solo sale para un bloqueo que este usuario puede crear (nuevo viene en la dirección)
            var bloqueos = _bloqueos.ListarPorDoctor(id);
            var avisar = bloqueos.Any(b => b.Bloqueo_id == nuevo
                && (!b.EsDeTodaLaClinica || User.IsInRole(Roles.Administrador)));

            return View(nameof(Bloqueos), new BloqueosDoctorViewModel
            {
                Doctor = doctor,
                Bloqueos = bloqueos,
                Formulario = formulario,
                CitasAfectadas = avisar ? _bloqueos.ListarCitasAfectadas(nuevo!.Value) : new List<Cita>()
            });
        }
    }
}
