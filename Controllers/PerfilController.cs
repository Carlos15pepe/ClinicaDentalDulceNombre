using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Diagnostics;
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

        // Inicializamos las dependencias necesarias
        // La connection string para la BD y el logger para registrar eventos
        public PerfilController(IConfiguration configuration, ILogger<PerfilController> logger, OdontogramaADORepository odontogramas)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
            _odontogramas = odontogramas;
        }

        // Página principal del perfil - muestra la información del usuario actual
        // Busca automáticamente si es doctor o paciente usando el email
        public IActionResult Index()
        {
            try
            {
                // Obtenemos el email del usuario logueado
                var userEmail = User.FindFirstValue(ClaimTypes.Email);

                _logger.LogInformation($"Buscando perfil - Name: {User.Identity.Name}, Email: {userEmail}");

                // Si no hay email, usamos el nombre como respaldo
                if (string.IsNullOrEmpty(userEmail))
                {
                    _logger.LogWarning("No se encontró ClaimTypes.Email, usando User.Identity.Name");
                    userEmail = User.Identity.Name;
                }

                if (string.IsNullOrEmpty(userEmail))
                {
                    _logger.LogWarning("No se pudo obtener identificación del usuario");
                    return View(ObtenerPerfilPorDefecto());
                }

                _logger.LogInformation($"Cargando perfil para: {userEmail}");

                // Primero buscamos si es doctor
                var doctor = ObtenerDoctorPorEmail(userEmail);
                if (doctor != null)
                {
                    _logger.LogInformation($"DOCTOR ENCONTRADO: {doctor.Nombre}");

                    var perfilCompleto = new PerfilCompletoViewModel
                    {
                        Doctor = doctor,
                        EsPaciente = false,
                        CitasProgramadas = 5,
                        CitasCompletadas = 12,
                        Calificacion = 4.8
                    };

                    return View(perfilCompleto);
                }

                // Si no es doctor, buscamos si es paciente
                var paciente = ObtenerPacientePorEmail(userEmail);
                if (paciente != null)
                {
                    _logger.LogInformation($"PACIENTE ENCONTRADO: {paciente.Nombre}");

                    var perfilCompleto = new PerfilCompletoViewModel
                    {
                        Paciente = paciente,
                        EsPaciente = true,
                        CitasProgramadas = 3,
                        CitasCompletadas = 8,
                        Calificacion = 0
                    };

                    CargarOdontogramas(perfilCompleto);
                    return View(perfilCompleto);
                }

                // Si no encontramos en ninguna tabla, mostramos perfil por defecto
                _logger.LogWarning($"No se encontró perfil para: {userEmail}");
                return View(ObtenerPerfilPorDefecto());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en PerfilController Index");
                return View(ObtenerPerfilPorDefecto());
            }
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
                _logger.LogError(ex, "Error en ObtenerDoctorPorEmail para {Email}", email);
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
                _logger.LogError(ex, "Error en ObtenerPacientePorEmail para {Email}", email);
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

        // Crea un perfil por defecto cuando no encontramos al usuario
        // Esto evita que la aplicación falle y da mejor experiencia al usuario
        private PerfilCompletoViewModel ObtenerPerfilPorDefecto()
        {
            return new PerfilCompletoViewModel
            {
                Doctor = new Doctor
                {
                    Nombre = User.Identity.Name ?? "Usuario del Sistema",
                    Email = User.FindFirstValue(ClaimTypes.Email) ?? "usuario@ejemplo.com",
                    Telefono = "+123 456 7890",
                    Rol_nombre = "Usuario del Sistema",
                    Especialidad = "Odontología General"
                },
                EsPaciente = false,
                CitasProgramadas = 5,
                CitasCompletadas = 12,
                Calificacion = 4.8
            };
        }
    }
}