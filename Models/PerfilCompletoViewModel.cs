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

        // Métricas del usuario para mostrar en el perfil
        public int CitasProgramadas { get; set; }
        public int CitasCompletadas { get; set; }
        public double Calificacion { get; set; }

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
            VALOR POR DEFECTO: Email genérico si no existe
        */
        public string Email
        {
            get
            {
                return EsPaciente ? Paciente?.Email ?? "email@ejemplo.com" : Doctor?.Email ?? "email@ejemplo.com";
            }
        }

        /*
            PROPIEDAD CALCULADA: Telefono
            LÓGICA: Retorna el teléfono según el tipo de usuario
            VALOR POR DEFECTO: Número genérico si no existe
        */
        public string Telefono
        {
            get
            {
                return EsPaciente ? Paciente?.Telefono ?? "+123 456 7890" : Doctor?.Telefono ?? "+123 456 7890";
            }
        }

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
            VALOR POR DEFECTO: "Odontología General" si no hay especialidad definida
        */
        public string EspecialidadODescripcion
        {
            get
            {
                return EsPaciente ? "Paciente de la clínica" : Doctor?.Especialidad ?? "Odontología General";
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
