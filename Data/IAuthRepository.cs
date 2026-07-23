using ClinicaDentalDulceNombre.Models;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        INTERFACE: IAuthRepository
        DESCRIPCIÓN: Define el contrato para las operaciones de autenticación y gestión de usuarios
        FUNCIONALIDADES: Login, registro de pacientes y doctores, gestión de contraseñas y recuperación
        ALCANCE: Proporciona la base para la implementación del sistema de seguridad y autenticación
    */
    public interface IAuthRepository
    {
        /*
            MÉTODO: LoginAsync
            DESCRIPCIÓN: Autentica un usuario en el sistema mediante email y contraseña
            PARÁMETROS: email (credencial), password (contraseña)
            RETORNO: UsuarioSistema autenticado o null si falla
            USO: Para el proceso de inicio de sesión en la aplicación
        */
        Task<UsuarioSistema> LoginAsync(string email, string password);

        /*
            MÉTODO: RegistrarPacienteAsync
            DESCRIPCIÓN: Registra un nuevo paciente en el sistema
            PARÁMETROS: model (datos de registro del paciente)
            RETORNO: bool indicando éxito o fallo del registro
            USO: Para el proceso de registro de nuevos pacientes
        */
        Task<bool> RegistrarPacienteAsync(UsuarioRegistro model);

        /*
            MÉTODO: RegistrarDoctorAsync
            DESCRIPCIÓN: Registra un nuevo doctor en el sistema
            PARÁMETROS: model (datos de registro), doctorCreadorId (ID del doctor que realiza el registro)
            RETORNO: bool indicando éxito o fallo del registro
            USO: Para el proceso de registro de nuevos doctores por administradores
        */
        Task<bool> RegistrarDoctorAsync(UsuarioRegistro model, int doctorCreadorId);

        /*
            MÉTODO: CambiarPasswordAsync
            DESCRIPCIÓN: Cambia la contraseña de un usuario sin requerir la contraseña actual
            PARÁMETROS: email (identificación), newPassword (nueva contraseña)
            RETORNO: bool indicando éxito o fallo del cambio
            USO: Para procesos de recuperación o administración de contraseñas
        */
        Task<bool> CambiarPasswordAsync(string email, string newPassword);

        /*
            MÉTODO: CambiarPasswordConActualAsync
            DESCRIPCIÓN: Cambia la contraseña de un usuario requiriendo la contraseña actual
            PARÁMETROS: email (identificación), currentPassword (contraseña actual), newPassword (nueva contraseña)
            RETORNO: bool indicando éxito o fallo del cambio
            USO: Para cambio voluntario de contraseña por parte del usuario
        */
        Task<bool> CambiarPasswordConActualAsync(string email, string currentPassword, string newPassword);

        /*
            MÉTODO: SolicitarRecuperacionPasswordAsync
            DESCRIPCIÓN: Inicia el proceso de recuperación de contraseña generando un token
            PARÁMETROS: email (usuario que solicita recuperación)
            RETORNO: bool indicando éxito o fallo de la solicitud
            USO: Para el flujo de "olvidé mi contraseña"
        */
        Task<bool> SolicitarRecuperacionPasswordAsync(string email);

        /*
            MÉTODO: VerificarTokenRecuperacionAsync
            DESCRIPCIÓN: Valida un token de recuperación de contraseña
            PARÁMETROS: email (usuario), token (token de verificación)
            RETORNO: bool indicando validez del token
            USO: Para verificar tokens en el proceso de recuperación de contraseña
        */
        Task<bool> VerificarTokenRecuperacionAsync(string email, string token);

        /*
            MÉTODO: ObtenerUsuarioPorEmailAsync
            DESCRIPCIÓN: Obtiene la información de un usuario mediante su email
            PARÁMETROS: email (dirección de correo del usuario)
            RETORNO: UsuarioSistema con la información del usuario
            USO: Para búsqueda y verificación de usuarios existentes
        */
        Task<UsuarioSistema> ObtenerUsuarioPorEmailAsync(string email);

        /*
            MÉTODO: ExisteEmailAsync
            DESCRIPCIÓN: Verifica si un email ya está registrado en el sistema
            PARÁMETROS: email (dirección de correo a verificar)
            RETORNO: bool indicando si el email existe o no
            USO: Para validar duplicados durante el registro de usuarios
        */
        Task<bool> ExisteEmailAsync(string email);
    }
}