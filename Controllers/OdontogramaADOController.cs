using System.Security.Claims;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaDentalDulceNombre.Controllers
{
    /*
        CONTROLADOR: OdontogramaADOController
        PERMISOS:
            Ver/{id}            cualquier usuario con sesión; un Paciente solo si el odontograma es suyo
                                (si no, Acceso denegado). Personal (Doctor/Administrador) ve todos.
            MisOdontogramas     solo Paciente; el id sale de la sesión, nunca de la URL.
            Historial/{id}      solo Personal; id = id del paciente.
            Editar/{id}         solo Personal (GET y POST); id = id del diagnóstico. Crea el odontograma
                                de la consulta o lo edita durante las 24 horas siguientes a su registro.
        Los ids de Doctores y Pacientes salen de tablas distintas y pueden coincidir, por eso
        la pertenencia siempre se comprueba junto con el rol.
        Mensajes de redirección: TempData["Success"] / TempData["Error"] (los muestra _Layout).
    */
    [Authorize]
    public class OdontogramaADOController : Controller
    {
        public const string MensajePlazoVencido =
            "Este odontograma ya no se puede editar: pasaron más de 24 horas desde que se registró. " +
            "Para corregirlo, registre un odontograma nuevo en otra consulta.";

        public const string MensajeErrorGenerico =
            "No se pudo guardar el odontograma. Intente nuevamente o contacte al administrador.";

        private readonly OdontogramaADORepository _repo;
        private readonly PacienteADORepository _pacientes;
        private readonly DiagnosticoADORepository _diagnosticos;
        private readonly ILogger<OdontogramaADOController> _logger;

        public OdontogramaADOController(OdontogramaADORepository repo, PacienteADORepository pacientes,
            DiagnosticoADORepository diagnosticos, ILogger<OdontogramaADOController> logger)
        {
            _repo = repo;
            _pacientes = pacientes;
            _diagnosticos = diagnosticos;
            _logger = logger;
        }

        // GET /OdontogramaADO/Ver/5
        public IActionResult Ver(int id)
        {
            var odontograma = _repo.ObtenerPorId(id);
            if (odontograma is null)
                return NotFound();

            if (!PuedeVer(odontograma))
                return Forbid(); // la cookie redirige a /Home/AccessDenied

            return View(odontograma);
        }

        // GET /OdontogramaADO/MisOdontogramas
        [Authorize(Roles = Roles.Paciente)]
        public IActionResult MisOdontogramas()
        {
            var idPaciente = IdUsuario();
            if (idPaciente is null)
                return Forbid();

            return View("Historial", CrearHistorial(idPaciente.Value, User.Identity?.Name, esVistaDelPaciente: true));
        }

        // GET /OdontogramaADO/Historial/5 (id del paciente)
        [Authorize(Roles = Roles.Personal)]
        public IActionResult Historial(int id)
        {
            var paciente = _pacientes.GetById(id);
            if (paciente is null)
                return NotFound();

            return View(CrearHistorial(id, paciente.Nombre, esVistaDelPaciente: false));
        }

        // GET /OdontogramaADO/Editar/5 (id del diagnóstico)
        [Authorize(Roles = Roles.Personal)]
        [HttpGet]
        public IActionResult Editar(int id)
        {
            var diagnostico = _diagnosticos.GetById(id);
            if (diagnostico is null)
                return NotFound();

            var existente = _repo.ObtenerPorDiagnostico(id);
            if (existente is { Editable: false })
            {
                TempData["Error"] = MensajePlazoVencido;
                return RedirectToAction(nameof(Ver), new { id = existente.IdOdontograma });
            }

            var modelo = CrearVistaEditor(diagnostico, existente);
            if (existente is null)
                Precargar(modelo, diagnostico);

            return View(modelo);
        }

        // POST /OdontogramaADO/Editar/5 (id del diagnóstico)
        [Authorize(Roles = Roles.Personal)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(int id, OdontogramaEditarFormulario formulario)
        {
            var diagnostico = _diagnosticos.GetById(id);
            if (diagnostico is null)
                return NotFound();

            // El plazo se revisa aquí para avisar antes y, de nuevo, en el procedimiento (respuesta -3)
            var existente = _repo.ObtenerPorDiagnostico(id);
            if (existente is { Editable: false })
            {
                TempData["Error"] = MensajePlazoVencido;
                return RedirectToAction(nameof(Ver), new { id = existente.IdOdontograma });
            }

            var modelo = CrearVistaEditor(diagnostico, existente);
            modelo.Denticion = formulario.Denticion;
            modelo.Observaciones = formulario.Observaciones;
            modelo.MarcasJson = formulario.MarcasJson;

            if (!OdontogramaHelper.IntentarLeerMarcas(formulario.MarcasJson, out var leidas, out var errorJson))
            {
                ModelState.AddModelError(string.Empty, errorJson!);
                // Un JSON roto no se puede volver a mostrar: el editor arranca con lo último guardado
                modelo.MarcasJson = OdontogramaHelper.SerializarMarcas(existente?.Marcas ?? new List<OdontogramaMarca>());
                return View(modelo);
            }

            var marcas = OdontogramaHelper.NormalizarMarcas(leidas);
            var observaciones = OdontogramaHelper.NormalizarTexto(formulario.Observaciones);
            foreach (var error in OdontogramaHelper.Validar(formulario.Denticion, marcas, observaciones))
                ModelState.AddModelError(string.Empty, error);

            if (!ModelState.IsValid)
                return View(modelo);

            ResultadoGuardarOdontograma resultado;
            try
            {
                resultado = _repo.Guardar(id, formulario.Denticion!, observaciones, marcas, DescribirUsuario());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar el odontograma del diagnóstico {IdDiagnostico}", id);
                ModelState.AddModelError(string.Empty, MensajeErrorGenerico);
                return View(modelo);
            }

            switch (resultado.Resultado)
            {
                case ResultadoOdontograma.Creado:
                case ResultadoOdontograma.Actualizado:
                    TempData["Success"] = resultado.Resultado == ResultadoOdontograma.Creado
                        ? "Odontograma registrado correctamente."
                        : "Odontograma actualizado correctamente.";
                    return RedirectToAction(nameof(Ver), new { id = resultado.IdOdontograma });

                case ResultadoOdontograma.PlazoVencido:
                    TempData["Error"] = MensajePlazoVencido;
                    var vencido = _repo.ObtenerPorDiagnostico(id);
                    return vencido is null ? NotFound() : RedirectToAction(nameof(Ver), new { id = vencido.IdOdontograma });

                case ResultadoOdontograma.DiagnosticoNoEncontrado:
                    return NotFound();

                case ResultadoOdontograma.DatosInvalidos:
                    // C# valida lo mismo que el procedimiento; si llega aquí, las reglas se desalinearon
                    _logger.LogWarning("sp_guardar_odontograma rechazó datos que pasaron OdontogramaHelper.Validar (diagnóstico {IdDiagnostico})", id);
                    ModelState.AddModelError(string.Empty, "Los datos del odontograma no son válidos. Revise los hallazgos e intente nuevamente.");
                    return View(modelo);

                default:
                    ModelState.AddModelError(string.Empty, MensajeErrorGenerico);
                    return View(modelo);
            }
        }

        // ---------- auxiliares ----------

        private OdontogramaHistorialVistaModelo CrearHistorial(int idPaciente, string? nombre, bool esVistaDelPaciente)
        {
            var lista = _repo.ListarPorPaciente(idPaciente);
            return new OdontogramaHistorialVistaModelo
            {
                IdPaciente = idPaciente,
                PacienteNombre = nombre,
                EsVistaDelPaciente = esVistaDelPaciente,
                Odontogramas = lista,
                Ultimo = lista.Count > 0 ? _repo.ObtenerPorId(lista[0].IdOdontograma) : null
            };
        }

        private static OdontogramaEditarVistaModelo CrearVistaEditor(Diagnostico diagnostico, Odontograma? existente) => new()
        {
            IdDiagnostico = diagnostico.IdDiagnostico,
            IdPaciente = diagnostico.IdPaciente,
            PacienteNombre = diagnostico.PacienteNombre,
            DoctorNombre = diagnostico.DoctorNombre,
            CitaFecha = diagnostico.CitaFecha,
            IdOdontograma = existente?.IdOdontograma,
            EditableHasta = existente?.EditableHasta,
            Denticion = existente?.Denticion ?? OdontogramaDenticion.Permanente,
            Observaciones = existente?.Observaciones,
            MarcasJson = OdontogramaHelper.SerializarMarcas(existente?.Marcas ?? new List<OdontogramaMarca>())
        };

        // Odontograma nuevo: parte del último del paciente (sin observaciones, que son de cada consulta).
        // Si no tiene ninguno, la dentición se sugiere por la edad.
        private void Precargar(OdontogramaEditarVistaModelo modelo, Diagnostico diagnostico)
        {
            var ultimo = _repo.ObtenerUltimoDePaciente(diagnostico.IdPaciente, excluirDiagnostico: diagnostico.IdDiagnostico);
            if (ultimo is not null)
            {
                modelo.Denticion = ultimo.Denticion;
                modelo.MarcasJson = OdontogramaHelper.SerializarMarcas(ultimo.Marcas);
                modelo.PrecargadoDeFechaCita = ultimo.FechaCita;
                modelo.PrecargadoCantidad = ultimo.Marcas.Count;
                return;
            }

            var paciente = _pacientes.GetById(diagnostico.IdPaciente);
            var fechaCita = DateTime.TryParseExact(diagnostico.CitaFecha, "dd/MM/yyyy HH:mm",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var f)
                ? f : HoraCostaRica.Ahora;
            modelo.Denticion = OdontogramaHelper.DenticionSugerida(paciente?.Fecha_nacimiento, fechaCita);
        }

        // Para la bitácora: "Nombre (Rol, id N)"
        private string DescribirUsuario()
        {
            var nombre = User.Identity?.Name;
            var rol = User.FindFirst(ClaimTypes.Role)?.Value ?? "sin rol";
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "?";
            return $"{(string.IsNullOrWhiteSpace(nombre) ? "(sin nombre)" : nombre)} ({rol}, id {id})";
        }

        private bool EsPersonal() => User.IsInRole(Roles.Doctor) || User.IsInRole(Roles.Administrador);

        private bool PuedeVer(Odontograma odontograma) =>
            EsPersonal() || (User.IsInRole(Roles.Paciente) && IdUsuario() == odontograma.IdPaciente);

        private int? IdUsuario() =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    }
}
