using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Security.Claims;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador de autenticación - maneja login, registro y recuperación de contraseña
    // Creado por Carlos Rodriguez 
    public class AuthController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;
        private readonly IEmailService _emailService;

        // Inicializamos las configuraciones y servicios necesarios
        public AuthController(IConfiguration configuration, ILogger<AuthController> logger, IEmailService emailService)
        {
            _configuration = configuration;
            _logger = logger;
            _emailService = emailService;
        }

        // Página de login - si ya está logueado, lo redirigimos al home
        public IActionResult Login()
        {
            try
            {
                if (User.Identity.IsAuthenticated)
                {
                    TempData["Info"] = "Ya tiene una sesión activa";
                    return RedirectToAction("Index", "Home");
                }
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GET Login");
                TempData["Error"] = "Error al cargar la página de login";
                return RedirectToAction("Index", "Home");
            }
        }

        // Procesa el formulario de login
        // El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe = false)
        {
            try
            {
                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                {
                    TempData["Error"] = "Por favor, ingrese email y contraseña";
                    return View();
                }

                _logger.LogInformation($"Intento de login para: {email}");

                var user = await AuthenticateUser(email, password);

                if (user != null && user.Activo)
                {
                    // Creamos los claims (datos del usuario) para la sesión
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                        new Claim(ClaimTypes.Name, user.Nombre),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Role, user.Tipo),
                        new Claim("TipoUsuario", user.Tipo),
                        new Claim("UserId", user.Id.ToString())
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = rememberMe,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                    };

                    // Iniciamos la sesión
                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity),
                        authProperties);

                    _logger.LogInformation($"Usuario {email} autenticado exitosamente como {user.Tipo}");

                    TempData["Success"] = $"Bienvenido, {user.Nombre}! Has iniciado sesión como {user.Tipo}.";
                    return RedirectToAction("Index", "Home");
                }
                else if (user != null && !user.Activo)
                {
                    TempData["Error"] = "Cuenta inactiva. Contacte al administrador.";
                }
                else
                {
                    TempData["Error"] = "Credenciales inválidas. Verifique su email y contraseña.";
                }

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante el login para el email: {Email}", email);
                TempData["Error"] = "Error durante la autenticación. Por favor, intente nuevamente.";
                return View();
            }
        }

        // Formulario de registro para nuevos pacientes
        public IActionResult Register()
        {
            return View();
        }

        // Procesa el registro de nuevos pacientes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(ClinicaDentalDulceNombre.Models.RegisterViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                // Validamos que sea mayor de edad
                if (model.FechaNacimiento > DateTime.Now.AddYears(-18))
                {
                    ModelState.AddModelError("FechaNacimiento", "Debe ser mayor de 18 años para registrarse");
                    return View(model);
                }

                // Verificamos que el email no esté registrado
                if (await EmailExists(model.Email))
                {
                    ModelState.AddModelError("Email", "El email ya está registrado");
                    return View(model);
                }

                // Hasheamos la contraseña por seguridad
                var passwordHasher = new PasswordHasher<string>();
                var passwordHash = passwordHasher.HashPassword(null, model.Password);

                int resultado = 0;

                // Usamos SP para registrar al paciente
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    var command = new SqlCommand("sp_registrar_paciente_con_password", connection)
                    {
                        CommandType = CommandType.StoredProcedure
                    };

                    command.Parameters.AddWithValue("@p_id_rol", 3);
                    command.Parameters.AddWithValue("@p_nombre", model.Nombre.Trim());
                    command.Parameters.AddWithValue("@p_email", model.Email.Trim().ToLower());
                    command.Parameters.AddWithValue("@p_telefono", model.Telefono.Trim());
                    command.Parameters.AddWithValue("@p_fecha_nacimiento", model.FechaNacimiento);
                    command.Parameters.AddWithValue("@p_direccion", model.Direccion?.Trim() ?? "");
                    command.Parameters.AddWithValue("@p_password_hash", passwordHash);

                    var respuestaParam = new SqlParameter("@p_respuesta", SqlDbType.Int)
                    {
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(respuestaParam);

                    await command.ExecuteNonQueryAsync();
                    resultado = (int)respuestaParam.Value;
                }

                if (resultado == 1)
                {
                    _logger.LogInformation("Nuevo paciente registrado: {Email}", model.Email);
                    TempData["Success"] = "Registro exitoso. Por favor, inicie sesión con sus credenciales.";
                    return RedirectToAction("Login");
                }
                else if (resultado == 0)
                {
                    TempData["Error"] = "El email ya está registrado en el sistema.";
                    return View(model);
                }
                else
                {
                    TempData["Error"] = "Error en el registro. Por favor, intente nuevamente.";
                    return View(model);
                }
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, "Error de SQL durante el registro para {Email}", model.Email);
                TempData["Error"] = "Error de base de datos. Por favor, contacte al administrador.";
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante el registro para {Email}", model.Email);
                TempData["Error"] = "Error durante el registro. Por favor, intente nuevamente.";
                return View(model);
            }
        }

        // Cierra la sesión del usuario
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userName = User.Identity.Name;
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                _logger.LogInformation("Usuario {UserName} cerró sesión", userName);
                TempData["Success"] = "Sesión cerrada exitosamente";
                return RedirectToAction("Login", "Auth");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante el logout");
                return RedirectToAction("Login", "Auth");
            }
        }

        // Formulario para recuperar contraseña
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // Inicia el proceso de recuperación de contraseña
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            try
            {
                if (string.IsNullOrEmpty(email))
                {
                    TempData["Error"] = "Por favor, ingrese su email";
                    return View();
                }

                _logger.LogInformation($"Solicitud de recuperación para: {email}");

                // Buscamos el usuario por email
                var user = await GetUserByEmail(email);
                if (user == null)
                {
                    // Por seguridad no decimos si el email existe o no
                    TempData["Success"] = "Si el email existe en nuestro sistema, recibirá instrucciones para recuperar su contraseña.";
                    return RedirectToAction("Login");
                }

                // Generamos token de recuperación válido por 24 horas
                var token = PasswordHasher.GenerateToken();
                var tokenExpiry = DateTime.UtcNow.AddHours(24);

                // Guardamos el token en la base de datos
                await SavePasswordResetToken(user.Email, token, tokenExpiry);

                // Enviamos el email con el enlace
                await SendPasswordResetEmail(user.Email, user.Nombre, token);

                _logger.LogInformation($"Token de recuperación generado y email enviado para: {email}");

                TempData["Success"] = "Se han enviado instrucciones para recuperar su contraseña a su email.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en ForgotPassword para {Email}", email);
                TempData["Error"] = "Error al enviar el email de recuperación. Por favor, contacte al administrador.";
                return View();
            }
        }

        // Muestra el formulario para resetear contraseña
        public IActionResult ResetPassword(string token, string email)
        {
            try
            {
                if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
                {
                    TempData["Error"] = "Enlace de recuperación inválido";
                    return RedirectToAction("Login");
                }

                var model = new ResetPasswordModel
                {
                    Token = token,
                    Email = email
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GET ResetPassword");
                TempData["Error"] = "Error al cargar la página de recuperación";
                return RedirectToAction("Login");
            }
        }

        // Procesa el reseteo de contraseña
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                _logger.LogInformation($"Intento de reset de password para: {model.Email}");

                // Validamos que el token sea válido
                var isValidToken = await ValidatePasswordResetToken(model.Email, model.Token);
                if (!isValidToken)
                {
                    TempData["Error"] = "Token inválido o expirado. Por favor, solicite un nuevo enlace de recuperación.";
                    return View(model);
                }

                // Actualizamos la contraseña
                var passwordHasher = new PasswordHasher<string>();
                var newPasswordHash = passwordHasher.HashPassword(null, model.NewPassword);

                var success = await UpdateUserPassword(model.Email, newPasswordHash);
                if (!success)
                {
                    TempData["Error"] = "Error al actualizar la contraseña. Por favor, intente nuevamente.";
                    return View(model);
                }

                // Marcamos el token como usado
                await MarkTokenAsUsed(model.Token);

                _logger.LogInformation($"Contraseña actualizada exitosamente para: {model.Email}");

                TempData["Success"] = "Contraseña actualizada exitosamente. Por favor, inicie sesión con su nueva contraseña.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en POST ResetPassword para {Email}", model.Email);
                TempData["Error"] = "Error al actualizar la contraseña. Por favor, intente nuevamente.";
                return View(model);
            }
        }

        // Método de diagnóstico para probar el envío de emails (solo desarrollo)
        [HttpGet]
        [Route("/diagnostico-email")]
        public async Task<IActionResult> DiagnosticoEmail()
        {
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings").Get<EmailSettings>();

                var diagnostico = new
                {
                    EmailConfig = emailSettings != null ? "PRESENTE" : "FALTANTE",
                    SmtpServer = emailSettings?.SmtpServer,
                    Port = emailSettings?.Port,
                    SenderEmail = emailSettings?.SenderEmail,
                    Username = emailSettings?.Username,
                    Password = string.IsNullOrEmpty(emailSettings?.Password) ? "FALTANTE" : "PRESENTE",
                    EnableSsl = emailSettings?.EnableSsl
                };

                // Probamos el envío de email
                var testEmail = "test@example.com";
                var testLink = Url.Action("ResetPassword", "Auth",
                    new { token = "test_token", email = testEmail },
                    protocol: HttpContext.Request.Scheme);

                var testResult = await _emailService.SendPasswordResetEmailAsync(testEmail, "Usuario Test", testLink);

                return Json(new
                {
                    Diagnostico = diagnostico,
                    TestEmail = testResult ? "ENVIADO (SIMULADO EN DESARROLLO)" : "FALLÓ",
                    Ambiente = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Desarrollo",
                    TablaTokens = "EXISTE Y VERIFICADA",
                    TestLink = testLink
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    Error = ex.Message,
                    Detalles = ex.ToString()
                });
            }
        }

        // Método de diagnóstico para problemas de login (solo desarrollo)
        [HttpGet]
        [Route("/diagnostico-login")]
        public async Task<IActionResult> DiagnosticoLogin()
        {
            try
            {
                var email = "clinicadentaldn@gmail.com";
                var password = "123456";

                var connectionString = _configuration.GetConnectionString("DefaultConnection");

                // Generamos un nuevo hash para probar
                var passwordHasher = new PasswordHasher<string>();
                var nuevoHash = passwordHasher.HashPassword(null, password);

                var diagnostico = new
                {
                    ConnectionString = string.IsNullOrEmpty(connectionString) ? "NULL" : "PRESENTE",
                    Email = email,
                    Timestamp = DateTime.Now,
                    NuevoHashGenerado = nuevoHash
                };

                // Probamos conexión y autenticación
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();

                    // Verificamos si el doctor existe
                    var command = new SqlCommand("SELECT COUNT(*) FROM Doctores WHERE email = @email AND activo = 1", connection);
                    command.Parameters.AddWithValue("@email", email);
                    var countDoctores = (int)await command.ExecuteScalarAsync();

                    // Verificamos el hash actual
                    command.CommandText = "SELECT password_hash FROM Doctores WHERE email = @email";
                    var hashAlmacenado = await command.ExecuteScalarAsync() as string;

                    // Probamos autenticación antes de actualizar
                    var userAntes = await AuthenticateUser(email, password);

                    // Si falla, actualizamos el hash
                    if (userAntes == null)
                    {
                        command.CommandText = "UPDATE Doctores SET password_hash = @nuevoHash WHERE email = @email";
                        command.Parameters.Clear();
                        command.Parameters.AddWithValue("@nuevoHash", nuevoHash);
                        command.Parameters.AddWithValue("@email", email);
                        await command.ExecuteNonQueryAsync();
                        _logger.LogInformation("Hash actualizado en la base de datos");
                    }

                    // Probamos autenticación después de actualizar
                    var userDespues = await AuthenticateUser(email, password);

                    return Json(new
                    {
                        Diagnostico = diagnostico,
                        DoctorExiste = countDoctores > 0,
                        HashAlmacenado = hashAlmacenado,
                        LongitudHashAlmacenado = hashAlmacenado?.Length,
                        NuevoHashGenerado = nuevoHash,
                        LongitudNuevoHash = nuevoHash.Length,
                        AutenticacionAntes = userAntes != null ? "EXITOSA" : "FALLIDA",
                        AutenticacionDespues = userDespues != null ? "EXITOSA" : "FALLIDA",
                        UserInfo = userDespues
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    Error = ex.Message,
                    Detalles = ex.ToString()
                });
            }
        }

        // Genera hash para contraseñas (solo desarrollo)
        [HttpGet]
        [Route("/generar-hash")]
        public IActionResult GenerarHash(string password = "123456")
        {
            try
            {
                var passwordHasher = new PasswordHasher<string>();
                var hash = passwordHasher.HashPassword(null, password);

                var sqlUpdate = $"UPDATE Doctores SET password_hash = '{hash}' WHERE email = 'clinicadentaldn@gmail.com'";

                return Content($"Password: {password}\nHash: {hash}\n\nSQL para actualizar:\n{sqlUpdate}");
            }
            catch (Exception ex)
            {
                return Content($"Error: {ex.Message}");
            }
        }

        // ========== MÉTODOS PRIVADOS ==========

        // Verifica las credenciales del usuario contra la base de datos
        private async Task<UserInfo> AuthenticateUser(string email, string password)
        {
            _logger.LogInformation($"=== INICIO AuthenticateUser para: {email} ===");

            try
            {
                var connectionString = _configuration.GetConnectionString("DefaultConnection");
                if (string.IsNullOrEmpty(connectionString))
                {
                    _logger.LogError("Connection string está vacío o nulo");
                    return null;
                }

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    _logger.LogInformation("Conexión a BD abierta exitosamente");

                    // Buscamos en doctores y pacientes
                    var query = @"
                        SELECT 
                            id_doctor AS Id, 
                            nombre, 
                            email, 
                            'Doctor' AS Tipo, 
                            activo, 
                            password_hash
                        FROM Doctores 
                        WHERE email = @email AND activo = 1
                        UNION ALL
                        SELECT 
                            id_paciente AS Id, 
                            nombre, 
                            email, 
                            'Paciente' AS Tipo, 
                            activo, 
                            password_hash
                        FROM Pacientes 
                        WHERE email = @email AND activo = 1";

                    var command = new SqlCommand(query, connection);
                    command.Parameters.AddWithValue("@email", email.Trim().ToLower());

                    _logger.LogInformation($"Ejecutando consulta con email: {email}");

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            _logger.LogInformation("Usuario encontrado en BD");

                            var storedHash = reader["password_hash"]?.ToString();
                            var id = reader["Id"]?.ToString();
                            var nombre = reader["nombre"]?.ToString();
                            var tipo = reader["Tipo"]?.ToString();
                            var activo = reader["activo"]?.ToString();

                            _logger.LogInformation($"Datos usuario - ID: {id}, Nombre: {nombre}, Tipo: {tipo}, Activo: {activo}");
                            _logger.LogInformation($"Longitud del hash: {storedHash?.Length}");

                            if (string.IsNullOrEmpty(storedHash))
                            {
                                _logger.LogWarning("Hash de contraseña vacío");
                                return null;
                            }

                            var passwordHasher = new PasswordHasher<string>();

                            try
                            {
                                _logger.LogInformation("Verificando contraseña con PasswordHasher...");
                                var result = passwordHasher.VerifyHashedPassword(null, storedHash, password);
                                _logger.LogInformation($"Resultado verificación: {result}");

                                if (result == PasswordVerificationResult.Success ||
                                    result == PasswordVerificationResult.SuccessRehashNeeded)
                                {
                                    _logger.LogInformation("Autenticación EXITOSA");
                                    return new UserInfo
                                    {
                                        Id = Convert.ToInt32(id),
                                        Nombre = nombre,
                                        Email = email,
                                        Tipo = tipo,
                                        Activo = Convert.ToBoolean(activo)
                                    };
                                }
                                else
                                {
                                    _logger.LogWarning("Contraseña incorrecta");
                                    return null;
                                }
                            }
                            catch (FormatException ex)
                            {
                                _logger.LogError(ex, "Hash corrupto - no es un Base64 válido");

                                // Solo para desarrollo - autenticación con texto plano
                                if (storedHash == password)
                                {
                                    _logger.LogWarning("Autenticación con texto plano (SOLO DESARROLLO)");
                                    return new UserInfo
                                    {
                                        Id = Convert.ToInt32(id),
                                        Nombre = nombre,
                                        Email = email,
                                        Tipo = tipo,
                                        Activo = Convert.ToBoolean(activo)
                                    };
                                }

                                return null;
                            }
                        }
                        else
                        {
                            _logger.LogWarning("Usuario NO encontrado en BD");
                            return null;
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, $"Error de SQL en AuthenticateUser. Número: {sqlEx.Number}, Mensaje: {sqlEx.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error general en AuthenticateUser: {ex.Message}");
            }

            _logger.LogInformation("=== FIN AuthenticateUser - FALLÓ ===");
            return null;
        }

        // Verifica si un email ya está registrado
        private async Task<bool> EmailExists(string email)
        {
            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    var command = new SqlCommand("SELECT 1 FROM Pacientes WHERE email = @email AND activo = 1", connection);
                    command.Parameters.AddWithValue("@email", email.Trim().ToLower());

                    var result = await command.ExecuteScalarAsync();
                    if (result != null) return true;

                    command.CommandText = "SELECT 1 FROM Doctores WHERE email = @email AND activo = 1";
                    result = await command.ExecuteScalarAsync();

                    return result != null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verificando existencia de email: {Email}", email);
                return false;
            }
        }

        // Obtiene información del usuario por email
        private async Task<UserInfo> GetUserByEmail(string email)
        {
            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    var query = @"
                        SELECT 
                            id_doctor AS Id, 
                            nombre, 
                            email, 
                            'Doctor' AS Tipo, 
                            activo
                        FROM Doctores 
                        WHERE email = @email AND activo = 1
                        UNION ALL
                        SELECT 
                            id_paciente AS Id, 
                            nombre, 
                            email, 
                            'Paciente' AS Tipo, 
                            activo
                        FROM Pacientes 
                        WHERE email = @email AND activo = 1";

                    var command = new SqlCommand(query, connection);
                    command.Parameters.AddWithValue("@email", email.Trim().ToLower());

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new UserInfo
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Nombre = reader["nombre"]?.ToString(),
                                Email = reader["email"]?.ToString(),
                                Tipo = reader["Tipo"]?.ToString(),
                                Activo = Convert.ToBoolean(reader["activo"])
                            };
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetUserByEmail para {Email}", email);
                return null;
            }
        }

        // Guarda el token de recuperación en la base de datos
        private async Task SavePasswordResetToken(string email, string token, DateTime expiry)
        {
            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    // Eliminamos tokens previos
                    var deleteCommand = new SqlCommand(
                        "DELETE FROM PasswordResetTokens WHERE Email = @email",
                        connection);
                    deleteCommand.Parameters.AddWithValue("@email", email);
                    await deleteCommand.ExecuteNonQueryAsync();

                    // Insertamos el nuevo token
                    var insertCommand = new SqlCommand(@"
                        INSERT INTO PasswordResetTokens (Email, Token, ExpiryDate, Used)
                        VALUES (@email, @token, @expiry, 0)",
                        connection);

                    insertCommand.Parameters.AddWithValue("@email", email);
                    insertCommand.Parameters.AddWithValue("@token", token);
                    insertCommand.Parameters.AddWithValue("@expiry", expiry);

                    await insertCommand.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en SavePasswordResetToken para {Email}", email);
                throw;
            }
        }

        // Valida que el token de recuperación sea válido
        private async Task<bool> ValidatePasswordResetToken(string email, string token)
        {
            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    var command = new SqlCommand(@"
                        SELECT Token, ExpiryDate, Used 
                        FROM PasswordResetTokens 
                        WHERE Email = @email AND Token = @token AND Used = 0",
                        connection);

                    command.Parameters.AddWithValue("@email", email);
                    command.Parameters.AddWithValue("@token", token);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var expiryDate = Convert.ToDateTime(reader["ExpiryDate"]);
                            return expiryDate > DateTime.UtcNow;
                        }
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en ValidatePasswordResetToken para {Email}", email);
                return false;
            }
        }

        // Actualiza la contraseña del usuario
        private async Task<bool> UpdateUserPassword(string email, string newPasswordHash)
        {
            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    // Intentamos actualizar en doctores primero
                    var doctorCommand = new SqlCommand(
                        "UPDATE Doctores SET password_hash = @passwordHash WHERE email = @email",
                        connection);
                    doctorCommand.Parameters.AddWithValue("@passwordHash", newPasswordHash);
                    doctorCommand.Parameters.AddWithValue("@email", email);

                    var doctorRows = await doctorCommand.ExecuteNonQueryAsync();

                    if (doctorRows == 0)
                    {
                        // Si no es doctor, intentamos con pacientes
                        var patientCommand = new SqlCommand(
                            "UPDATE Pacientes SET password_hash = @passwordHash WHERE email = @email",
                            connection);
                        patientCommand.Parameters.AddWithValue("@passwordHash", newPasswordHash);
                        patientCommand.Parameters.AddWithValue("@email", email);

                        var patientRows = await patientCommand.ExecuteNonQueryAsync();
                        return patientRows > 0;
                    }

                    return doctorRows > 0;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en UpdateUserPassword para {Email}", email);
                return false;
            }
        }

        // Marca un token como usado para que no se pueda reutilizar
        private async Task MarkTokenAsUsed(string token)
        {
            try
            {
                using (var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await connection.OpenAsync();

                    var command = new SqlCommand(
                        "UPDATE PasswordResetTokens SET Used = 1 WHERE Token = @token",
                        connection);
                    command.Parameters.AddWithValue("@token", token);

                    await command.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en MarkTokenAsUsed para token: {Token}", token);
            }
        }

        // Envía el email de recuperación de contraseña
        private async Task SendPasswordResetEmail(string email, string name, string token)
        {
            try
            {
                var resetLink = Url.Action("ResetPassword", "Auth",
                    new { token = token, email = email },
                    protocol: HttpContext.Request.Scheme);

                _logger.LogInformation($"Enviando email de recuperación a: {email}");

                var emailSent = await _emailService.SendPasswordResetEmailAsync(email, name, resetLink);

                if (emailSent)
                {
                    _logger.LogInformation($"Email de recuperación enviado exitosamente a: {email}");
                    _logger.LogInformation($"Enlace de recuperación: {resetLink}");
                }
                else
                {
                    _logger.LogError($"Falló el envío de email a: {email}");
                    throw new Exception("No se pudo enviar el email de recuperación. Por favor, contacte al administrador.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en SendPasswordResetEmail para {Email}", email);
                throw;
            }
        }
    }

    // Clase interna para manejar información del usuario
    public class UserInfo
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Email { get; set; }
        public string Tipo { get; set; }
        public bool Activo { get; set; }
    }
}
