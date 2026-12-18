using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Globalization;
using System.Security.Claims;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de perfiles - Creado por Carlos Rodriguez
    //   Gestión completa de perfiles de usuarios
    //  Funciona tanto para doctores como para pacientes
    // 
    [Authorize]
    public class PerfilController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<PerfilController> _logger;
        private readonly OdontogramaADORepository _odontogramas;
        private readonly CitaADORepository _citas;

        // Inicializamos las dependencias necesarias
        // La connection string para la BD y el logger para registrar eventos
        public PerfilController(IConfiguration configuration, ILogger<PerfilController> logger,
            OdontogramaADORepository odontogramas, CitaADORepository citas)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
            _odontogramas = odontogramas;
            _citas = citas;
        }

        // Página principal del perfil - muestra la información del usuario actual.
        // Los datos personales se buscan por el email de la sesión; las estadísticas y los
        // odontogramas, por el id y el rol de la sesión. Los logs no llevan el email.
        public IActionResult Index()
        {
            PerfilCompletoViewModel perfil;
            try
            {
                perfil = ObtenerPerfil();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en PerfilController Index");
                perfil = ObtenerPerfilPorDefecto();
            }

            CargarEstadisticas(perfil);
            perfil.InicioSesion = LeerInicioSesion();
            return View(perfil);
        }

        private PerfilCompletoViewModel ObtenerPerfil()
        {
            // Si no hay email, usamos el nombre como respaldo
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrEmpty(userEmail))
                userEmail = User.Identity?.Name;

            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("Perfil: la sesión no tiene email ni nombre");
                return ObtenerPerfilPorDefecto();
            }

            // Primero buscamos si es doctor
            var doctor = ObtenerDoctorPorEmail(userEmail);
            if (doctor != null)
                return new PerfilCompletoViewModel { Doctor = doctor, EsPaciente = false };

            // Si no es doctor, buscamos si es paciente
            var paciente = ObtenerPacientePorEmail(userEmail);
            if (paciente != null)
            {
                var perfil = new PerfilCompletoViewModel { Paciente = paciente, EsPaciente = true };
                CargarOdontogramas(perfil);
                return perfil;
            }

            // Si no encontramos en ninguna tabla, mostramos perfil por defecto
            _logger.LogWarning("Perfil: no se encontró el registro del usuario {Id}", User.FindFirstValue(ClaimTypes.NameIdentifier));
            return ObtenerPerfilPorDefecto();
        }

        // Estadísticas de citas: con rol Paciente, las suyas; con rol Doctor, las que atiende.
        // Siempre por el id de la sesión (como CargarOdontogramas). Otros roles no tienen citas
        // propias. Si falla, el perfil se muestra igual con el aviso.
        private void CargarEstadisticas(PerfilCompletoViewModel perfil)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                return;

            try
            {
                List<Cita> citas;
                if (User.IsInRole(Roles.Paciente))
                    citas = _citas.GetCitasPorPaciente(id);
                else if (User.IsInRole(Roles.Doctor))
                    citas = _citas.GetCitasPorDoctor(id);
                else
                    return;

                perfil.Estadisticas = EstadisticasPerfil.Calcular(citas, HoraCostaRica.Ahora);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar las estadísticas del usuario {Id} en el perfil", id);
                perfil.EstadisticasError = true;
            }
        }

        // Claim "InicioSesion" (UTC, formato "o") que pone AuthController.Login
        private DateTime? LeerInicioSesion()
        {
            var valor = User.FindFirstValue(AuthController.ClaimInicioSesion);
            return DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var utc)
                ? HoraCostaRica.DesdeUtc(utc)
                : null;
        }

        // Busca un doctor en la base de datos por su email
        // Usamos stored procedures por seguridad y mantenibilidad
        private Doctor ObtenerDoctorPorEmail(string email)
        {
            Doctor doctor = null;
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand("sp_obtener_doctor_por_email", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@Email", email.Trim().ToLower());
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            doctor = new Doctor
                            {
                                Doctor_id = Convert.ToInt32(reader["doctor_id"]),
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString(),
                                Email = reader["email"].ToString(),
                                Telefono = reader["telefono"].ToString(),
                                Especialidad = reader["especialidad"].ToString(),
                                Activo = Convert.ToBoolean(reader["activo"]),
                                Rol_nombre = reader["rol_nombre"].ToString()
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en ObtenerDoctorPorEmail");
            }
            return doctor;
        }

        // Busca un paciente en la base de datos por su email
        // IMPORTANTE: La fecha de nacimiento puede ser nula
        private Paciente ObtenerPacientePorEmail(string email)
        {
            Paciente paciente = null;
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand("sp_obtener_paciente_por_email", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@Email", email.Trim().ToLower());
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            paciente = new Paciente
                            {
                                Paciente_id = Convert.ToInt32(reader["paciente_id"]),
                                Rol_id = Convert.ToInt32(reader["rol_id"]),
                                Nombre = reader["nombre"].ToString(),
                                Email = reader["email"].ToString(),
                                Telefono = reader["telefono"].ToString(),
                                Direccion = reader["direccion"]?.ToString(),
                                Fecha_nacimiento = reader["fecha_nacimiento"] == DBNull.Value ? null : (DateTime?)reader["fecha_nacimiento"],
                                Activo = Convert.ToBoolean(reader["activo"]),
                                Cedula = reader["cedula"] as string,
                                Rol_nombre = reader["rol_nombre"].ToString()
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en ObtenerPacientePorEmail");
            }
            return paciente;
        }

        // "Mis odontogramas" en el perfil: solo con rol Paciente y por el id de la sesión (nunca por
        // el email), igual que OdontogramaADO/MisOdontogramas. Si falla, el perfil se muestra igual.
        private void CargarOdontogramas(PerfilCompletoViewModel perfil)
        {
            if (!User.IsInRole(Roles.Paciente) ||
                !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var idPaciente))
                return;

            try
            {
                perfil.Odontogramas = _odontogramas.ListarPorPaciente(idPaciente);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar los odontogramas del paciente {Id} en el perfil", idPaciente);
                perfil.OdontogramasError = true;
            }
        }

        // Perfil cuando no encontramos al usuario: solo con lo que trae la sesión, sin datos
        // inventados (el modelo muestra "No registrado" en lo que falte)
        private PerfilCompletoViewModel ObtenerPerfilPorDefecto()
        {
            return new PerfilCompletoViewModel
            {
                Doctor = new Doctor
                {
                    Nombre = User.Identity?.Name ?? "Usuario del Sistema",
                    Email = User.FindFirstValue(ClaimTypes.Email),
                    Rol_nombre = User.FindFirstValue(ClaimTypes.Role) ?? "Usuario del Sistema"
                },
                EsPaciente = false
            };
        }
    }
}