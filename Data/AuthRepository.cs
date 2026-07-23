using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Data
{
    // Repositorio para el sistema de autenticación - Creado por Carlos Rodriguez
    //   Maneja todo el login, registro y recuperación de contraseñas
    //  Seguridad con hash de contraseñas y tokens temporales
    // 
    public class AuthRepository : IAuthRepository
    {
        private readonly string _connectionString;

        // Inicializamos la conexión a la base de datos
        // Obtenemos la cadena de conexión desde la configuración
        public AuthRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        // Autentica un usuario en el sistema - verifica email y contraseña
        // También maneja la migración de usuarios que no tienen contraseña hash
        public async Task<UsuarioSistema> LoginAsync(string email, string password)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                using var command = new SqlCommand("sp_autenticar_usuario", connection);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@p_email", email);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var storedPasswordHash = reader["password_hash"] as string;

                    // Para migración: si no hay contraseña hash, permitir login y establecer contraseña
                    if (string.IsNullOrEmpty(storedPasswordHash))
                    {
                        var usuario = new UsuarioSistema
                        {
                            Id = reader.GetInt32("Id"),
                            Nombre = reader.GetString("nombre"),
                            Email = reader.GetString("email"),
                            Rol = reader.GetString("Tipo"),
                            RolId = reader.GetInt32("id_rol"),
                            Activo = reader.GetBoolean("activo"),
                            Especialidad = reader.IsDBNull("especialidad") ? null : reader.GetString("especialidad"),
                            Telefono = reader.IsDBNull("telefono") ? null : reader.GetString("telefono"),
                            FechaNacimiento = reader.IsDBNull("fecha_nacimiento") ? null : reader.GetDateTime("fecha_nacimiento"),
                            Direccion = reader.IsDBNull("direccion") ? null : reader.GetString("direccion")
                        };

                        // Establecer la contraseña proporcionada como nueva contraseña
                        await EstablecerPasswordPorDefectoAsync(usuario.Email, usuario.Rol, password);
                        return usuario;
                    }

                    // Verificar contraseña para usuarios con hash
                    if (PasswordHasher.VerifyPassword(password, storedPasswordHash))
                    {
                        return new UsuarioSistema
                        {
                            Id = reader.GetInt32("Id"),
                            Nombre = reader.GetString("nombre"),
                            Email = reader.GetString("email"),
                            Rol = reader.GetString("Tipo"),
                            RolId = reader.GetInt32("id_rol"),
                            Activo = reader.GetBoolean("activo"),
                            Especialidad = reader.IsDBNull("especialidad") ? null : reader.GetString("especialidad"),
                            Telefono = reader.IsDBNull("telefono") ? null : reader.GetString("telefono"),
                            FechaNacimiento = reader.IsDBNull("fecha_nacimiento") ? null : reader.GetDateTime("fecha_nacimiento"),
                            Direccion = reader.IsDBNull("direccion") ? null : reader.GetString("direccion")
                        };
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en LoginAsync: {ex.Message}");
                return null;
            }
        }

        // Registra un nuevo paciente en el sistema
        // IMPORTANTE: La contraseña se hashea antes de guardar en la BD
        public async Task<bool> RegistrarPacienteAsync(UsuarioRegistro model)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var rolId = await ObtenerRolIdAsync("Paciente");
                var passwordHash = PasswordHasher.HashPassword(model.Password);

                using var command = new SqlCommand("sp_registrar_paciente_con_password", connection);
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@p_id_rol", rolId);
                command.Parameters.AddWithValue("@p_nombre", model.Nombre);
                command.Parameters.AddWithValue("@p_email", model.Email);
                command.Parameters.AddWithValue("@p_telefono", model.Telefono);
                command.Parameters.AddWithValue("@p_fecha_nacimiento", model.FechaNacimiento);
                command.Parameters.AddWithValue("@p_direccion", model.Direccion ?? "");
                command.Parameters.AddWithValue("@p_password_hash", passwordHash);

                var outputParam = new SqlParameter("@p_respuesta", SqlDbType.Int);
                outputParam.Direction = ParameterDirection.Output;
                command.Parameters.Add(outputParam);

                await command.ExecuteNonQueryAsync();

                return (int)outputParam.Value == 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en RegistrarPacienteAsync: {ex.Message}");
                return false;
            }
        }

        // Registra un nuevo doctor en el sistema
        
        public async Task<bool> RegistrarDoctorAsync(UsuarioRegistro model, int doctorCreadorId)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var rolId = await ObtenerRolIdAsync("Doctor");
                var passwordHash = PasswordHasher.HashPassword(model.Password);

                using var command = new SqlCommand("sp_registrar_doctor_con_password", connection);
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@p_id_rol", rolId);
                command.Parameters.AddWithValue("@p_nombre", model.Nombre);
                command.Parameters.AddWithValue("@p_email", model.Email);
                command.Parameters.AddWithValue("@p_telefono", model.Telefono);
                command.Parameters.AddWithValue("@p_especialidad", "General");
                command.Parameters.AddWithValue("@p_password_hash", passwordHash);

                var outputParam = new SqlParameter("@p_respuesta", SqlDbType.Int);
                outputParam.Direction = ParameterDirection.Output;
                command.Parameters.Add(outputParam);

                await command.ExecuteNonQueryAsync();

                var resultado = (int)outputParam.Value == 1;

                if (resultado)
                {
                    await RegistrarCreacionDoctorAsync(await ObtenerUltimoIdDoctorAsync(), doctorCreadorId);
                }

                return resultado;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en RegistrarDoctorAsync: {ex.Message}");
                return false;
            }
        }

        // Cambia la contraseña de un usuario sin verificar la actual
        // Usado por administradores o en recuperación de contraseña
        public async Task<bool> CambiarPasswordAsync(string email, string newPassword)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var usuario = await ObtenerUsuarioPorEmailAsync(email);
                if (usuario == null) return false;

                var newPasswordHash = PasswordHasher.HashPassword(newPassword);

                using var command = new SqlCommand("sp_actualizar_password", connection);
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@p_email", email);
                command.Parameters.AddWithValue("@p_tipo_usuario", usuario.Rol);
                command.Parameters.AddWithValue("@p_nuevo_password_hash", newPasswordHash);

                var result = await command.ExecuteNonQueryAsync();
                return result > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CambiarPasswordAsync: {ex.Message}");
                return false;
            }
        }

        // Cambia la contraseña verificando primero la contraseña actual
        // Para cambios iniciados por el usuario por seguridad
        public async Task<bool> CambiarPasswordConActualAsync(string email, string currentPassword, string newPassword)
        {
            try
            {
                // Verificar que la contraseña actual es correcta
                var usuario = await LoginAsync(email, currentPassword);
                if (usuario == null) return false;

                // Cambiar a nueva contraseña
                return await CambiarPasswordAsync(email, newPassword);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en CambiarPasswordConActualAsync: {ex.Message}");
                return false;
            }
        }

        // Inicia el proceso de recuperación de contraseña
        // Genera un token temporal y lo guarda en la base de datos
        public async Task<bool> SolicitarRecuperacionPasswordAsync(string email)
        {
            try
            {
                var usuario = await ObtenerUsuarioPorEmailAsync(email);
                if (usuario == null) return false;

                var token = PasswordHasher.GenerateToken();

                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                using var command = new SqlCommand("sp_guardar_token_recuperacion", connection);
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@p_email", email);
                command.Parameters.AddWithValue("@p_token", token);
                command.Parameters.AddWithValue("@p_expiracion_horas", 1);

                await command.ExecuteNonQueryAsync();

                // TODO: Implementar envío de email aquí
                Console.WriteLine($"Token de recuperación para {email}: {token}");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en SolicitarRecuperacionPasswordAsync: {ex.Message}");
                return false;
            }
        }

        // Verifica si un token de recuperación es válido y no ha expirado
        public async Task<bool> VerificarTokenRecuperacionAsync(string email, string token)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                using var command = new SqlCommand("sp_verificar_token_recuperacion", connection);
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@p_email", email);
                command.Parameters.AddWithValue("@p_token", token);

                var outputParam = new SqlParameter("@p_valido", SqlDbType.Bit);
                outputParam.Direction = ParameterDirection.Output;
                command.Parameters.Add(outputParam);

                await command.ExecuteNonQueryAsync();

                return (bool)outputParam.Value;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en VerificarTokenRecuperacionAsync: {ex.Message}");
                return false;
            }
        }

        // Obtiene la información de un usuario por su email
        // Útil para verificar si un usuario existe antes de operaciones
        public async Task<UsuarioSistema> ObtenerUsuarioPorEmailAsync(string email)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                using var command = new SqlCommand("sp_autenticar_usuario", connection);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@p_email", email);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return new UsuarioSistema
                    {
                        Id = reader.GetInt32("Id"),
                        Nombre = reader.GetString("nombre"),
                        Email = reader.GetString("email"),
                        Rol = reader.GetString("Tipo"),
                        RolId = reader.GetInt32("id_rol"),
                        Activo = reader.GetBoolean("activo"),
                        Especialidad = reader.IsDBNull("especialidad") ? null : reader.GetString("especialidad"),
                        Telefono = reader.IsDBNull("telefono") ? null : reader.GetString("telefono")
                    };
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ObtenerUsuarioPorEmailAsync: {ex.Message}");
                return null;
            }
        }

        // Verifica si un email ya está registrado en el sistema
        // Para prevenir duplicados durante el registro de usuarios
        public async Task<bool> ExisteEmailAsync(string email)
        {
            try
            {
                var usuario = await ObtenerUsuarioPorEmailAsync(email);
                return usuario != null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ExisteEmailAsync: {ex.Message}");
                return false;
            }
        }

        // ========== MÉTODOS AUXILIARES PRIVADOS ==========

        // Obtiene el ID de un rol por su nombre
        // Si no encuentra el rol, retorna 2 (Paciente) por defecto
        private async Task<int> ObtenerRolIdAsync(string nombreRol)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT id_rol FROM Roles WHERE nombre_rol = @NombreRol";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@NombreRol", nombreRol);

                var result = await command.ExecuteScalarAsync();
                return result != null ? (int)result : 2;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ObtenerRolIdAsync: {ex.Message}");
                return 2;
            }
        }

        // Obtiene el ID del último doctor insertado
        // Para auditoría después de crear un nuevo doctor
        private async Task<int> ObtenerUltimoIdDoctorAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT MAX(id_doctor) FROM Doctores";
            using var command = new SqlCommand(query, connection);

            var result = await command.ExecuteScalarAsync();
            return result != DBNull.Value ? (int)result : 0;
        }

        // Establece una contraseña hash para usuarios sin contraseña
        // Para migración de usuarios existentes sin contraseña hash
        private async Task EstablecerPasswordPorDefectoAsync(string email, string tipoUsuario, string password)
        {
            try
            {
                var passwordHash = PasswordHasher.HashPassword(password);

                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                using var command = new SqlCommand("sp_actualizar_password", connection);
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@p_email", email);
                command.Parameters.AddWithValue("@p_tipo_usuario", tipoUsuario);
                command.Parameters.AddWithValue("@p_nuevo_password_hash", passwordHash);

                await command.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en EstablecerPasswordPorDefectoAsync: {ex.Message}");
            }
        }

        // Registra auditoría de creación de doctor
       
        private async Task RegistrarCreacionDoctorAsync(int doctorId, int doctorCreadorId)
        {
            // Implementar auditoría si es necesario
            await Task.CompletedTask;
        }
    }
}
