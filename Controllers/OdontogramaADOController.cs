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
        El editor (Editar GET/POST, solo Personal) llega en la fase 5.
        Los ids de Doctores y Pacientes salen de tablas distintas y pueden coincidir, por eso
        la pertenencia siempre se comprueba junto con el rol.
    */
    [Authorize]
    public class OdontogramaADOController : Controller
    {
        private readonly OdontogramaADORepository _repo;
        private readonly PacienteADORepository _pacientes;

        public OdontogramaADOController(OdontogramaADORepository repo, PacienteADORepository pacientes)
        {
            _repo = repo;
            _pacientes = pacientes;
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

        private bool EsPersonal() => User.IsInRole(Roles.Doctor) || User.IsInRole(Roles.Administrador);

        private bool PuedeVer(Odontograma odontograma) =>
            EsPersonal() || (User.IsInRole(Roles.Paciente) && IdUsuario() == odontograma.IdPaciente);

        private int? IdUsuario() =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    }
}
