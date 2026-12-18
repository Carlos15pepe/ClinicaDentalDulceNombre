namespace ClinicaDentalDulceNombre.Models
{
    /*
        MODELO DE VISTA: PerfilCompletoViewModel
        DESCRIPCIÓN: ViewModel para mostrar información completa del perfil de usuario
        FUNCIONALIDAD: Combina datos de Doctor y Paciente en una sola vista
        PATRÓN DE DISEÑO: ViewModel Pattern para representar datos específicos de la vista
    */
    public class PerfilCompletoViewModel
    {
        // Propiedades principales que almacenan los modelos de datos
        public Doctor? Doctor { get; set; }
        public Paciente? Paciente { get; set; }

        // Bandera para determinar el tipo de usuario en el sistema
        public bool EsPaciente { get; set; }

        // Estadísticas reales de citas del usuario de la sesión (PerfilController.CargarEstadisticas);
        // null si el rol no tiene citas propias o si falló la consulta (EstadisticasError)
        public EstadisticasPerfil? Estadisticas { get; set; }
        public bool EstadisticasError { get; set; }

        // Momento en que inició la sesión actual (claim "InicioSesion" del login); null en
        // sesiones creadas antes de que existiera el claim
        public DateTime? InicioSesion { get; set; }

        // Odontogramas del paciente con sesión (el más reciente primero); null si no aplica o si
        // falló la consulta (OdontogramasError). Se cargan por el id de la sesión, igual que MisOdontogramas.
        public List<OdontogramaResumen>? Odontogramas { get; set; }
        public bool OdontogramasError { get; set; }

        /*
            PROPIEDAD CALCULADA: NombreCompleto
            LÓGICA: Retorna el nombre según el tipo de usuario
            VALOR POR DEFECTO: "Paciente" o "Doctor" si el valor es nulo
        */
        public string NombreCompleto
        {
            get
            {
                return EsPaciente ? Paciente?.Nombre ?? "Paciente" : Doctor?.Nombre ?? "Doctor";
            }
        }

        /*
            PROPIEDAD CALCULADA: Email
            LÓGICA: Retorna el email según el tipo de usuario
            VALOR POR DEFECTO: "No registrado" si no existe (nunca un dato inventado)
        */
        public string Email
        {
            get
            {
                return ONoRegistrado(EsPaciente ? Paciente?.Email : Doctor?.Email);
            }
        }

        /*
            PROPIEDAD CALCULADA: Telefono
            LÓGICA: Retorna el teléfono según el tipo de usuario
            VALOR POR DEFECTO: "No registrado" si no existe (nunca un dato inventado)
        */
        public string Telefono
        {
            get
            {
                return ONoRegistrado(EsPaciente ? Paciente?.Telefono : Doctor?.Telefono);
            }
        }

        private static string ONoRegistrado(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? "No registrado" : valor;

        /*
            PROPIEDAD CALCULADA: TipoUsuario
            LÓGICA: Retorna el rol del usuario en el sistema
            VALOR POR DEFECTO: "Paciente" o "Usuario del Sistema" según corresponda
        */
        public string TipoUsuario
        {
            get
            {
                return EsPaciente ? Paciente?.Rol_nombre ?? "Paciente" : Doctor?.Rol_nombre ?? "Usuario del Sistema";
            }
        }

        /*
            PROPIEDAD CALCULADA: EspecialidadODescripcion
            LÓGICA: Para pacientes muestra descripción genérica, para doctores muestra especialidad
            VALOR POR DEFECTO: "No especificada" si no hay especialidad definida
        */
        public string EspecialidadODescripcion
        {
            get
            {
                return EsPaciente ? "Paciente de la clínica"
                    : string.IsNullOrWhiteSpace(Doctor?.Especialidad) ? "No especificada" : Doctor.Especialidad;
            }
        }

        /*
            PROPIEDAD CALCULADA: Direccion
            LÓGICA: Solo aplica para pacientes, doctores muestran "No aplica"
            VALOR POR DEFECTO: Mensaje indicando que no se especificó dirección
        */
        public string Direccion
        {
            get
            {
                return EsPaciente ? Paciente?.Direccion ?? "Dirección no especificada" : "No aplica";
            }
        }

        /*
            PROPIEDAD CALCULADA: CedulaFormateada
            LÓGICA: Solo aplica para pacientes; formato X-XXXX-XXXX
            VALOR POR DEFECTO: "No registrada" si el paciente no tiene cédula
        */
        public string CedulaFormateada
        {
            get
            {
                return EsPaciente && !string.IsNullOrEmpty(Paciente?.Cedula)
                    ? Paciente.CedulaFormateada
                    : "No registrada";
            }
        }

        /*
            PROPIEDAD CALCULADA: FechaNacimientoFormateada
            LÓGICA: Convierte DateTime a string con formato día/mes/año
            VALOR POR DEFECTO: "No especificada" si la fecha es nula
            FORMATO: Cultura local español (dd/MM/yyyy)
        */
        public string FechaNacimientoFormateada
        {
            get
            {
                return EsPaciente && Paciente?.Fecha_nacimiento != null
                    ? Paciente.Fecha_nacimiento.Value.ToString("dd/MM/yyyy")
                    : "No especificada";
            }
        }
    }
}
