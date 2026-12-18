using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Datos de prueba para la base temporal. Cada llamada crea registros nuevos con emails
    // únicos, porque la base es compartida por todas las clases de integración.
    public sealed class DatosPrueba
    {
        public const string NombrePaciente = "Paciente odontograma";
        public const string NombreDoctor = "Doctor odontograma";

        private readonly BaseDatosTemporalFixture _bd;

        public DatosPrueba(BaseDatosTemporalFixture bd) => _bd = bd;

        // IConfiguration con la cadena de la base temporal, para construir repositorios reales
        public IConfiguration Configuracion() => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = _bd.CadenaConexion })
            .Build();

        public int Escalar(string sql, params (string Nombre, object? Valor)[] parametros)
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(sql, conexion);
            foreach (var (nombre, valor) in parametros) cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private int IdRol(string nombre) => Escalar(
            "IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE nombre_rol = @n) INSERT INTO dbo.Roles (nombre_rol) VALUES (@n); " +
            "SELECT id_rol FROM dbo.Roles WHERE nombre_rol = @n", ("@n", nombre));

        private static string Sufijo() => Guid.NewGuid().ToString("N")[..12];

        public int CrearPaciente() => Escalar(
            "INSERT INTO dbo.Pacientes (id_rol, nombre, email, activo) OUTPUT inserted.id_paciente VALUES (@rol, @nombre, @email, 1)",
            ("@rol", IdRol("Paciente")), ("@nombre", NombrePaciente), ("@email", $"odo.{Sufijo()}@prueba.local"));

        public int CrearDoctor(string nombreDoctor = NombreDoctor) => Escalar(
            "INSERT INTO dbo.Doctores (id_rol, nombre, email, activo) OUTPUT inserted.id_doctor VALUES (@rol, @nombre, @email, 1)",
            ("@rol", IdRol("Doctor")), ("@nombre", nombreDoctor), ("@email", $"doc.{Sufijo()}@prueba.local"));

        // Crea doctor y cita completada (sin diagnóstico); devuelve el id de la cita
        public int CrearCita(int idPaciente, DateTime fechaCita, string nombreDoctor = NombreDoctor)
        {
            var idDoctor = CrearDoctor(nombreDoctor);
            return Escalar(
                "INSERT INTO dbo.Citas (id_paciente, id_doctor, fecha_hora, motivo, estado) OUTPUT inserted.id_cita " +
                "VALUES (@p, @d, @f, 'Control', 'completada')",
                ("@p", idPaciente), ("@d", idDoctor), ("@f", fechaCita));
        }

        public int CrearTratamiento() => Escalar(
            "INSERT INTO dbo.Tratamientos (nombre_tratamiento) OUTPUT inserted.id_tratamiento VALUES ('Revisión')");

        // Crea doctor, tratamiento, cita completada y diagnóstico; devuelve el id del diagnóstico
        public int CrearDiagnostico(int idPaciente, DateTime fechaCita, string nombreDoctor = NombreDoctor)
        {
            var idCita = CrearCita(idPaciente, fechaCita, nombreDoctor);
            var idTratamiento = CrearTratamiento();
            return Escalar(
                "INSERT INTO dbo.Diagnosticos (id_cita, id_paciente, id_doctor, id_tratamiento, fecha_diagnostico) " +
                "OUTPUT inserted.id_diagnostico SELECT @c, id_paciente, id_doctor, @t, dbo.fn_ahora_costa_rica() FROM dbo.Citas WHERE id_cita = @c",
                ("@c", idCita), ("@t", idTratamiento));
        }

        public int CrearDiagnostico() => CrearDiagnostico(CrearPaciente(), new DateTime(2026, 11, 20, 9, 0, 0));

        // Simula el paso del tiempo: fecha_registro = ahora (hora de Costa Rica, como la regla de 24 h) - minutos
        public void EnvejecerOdontograma(int idOdontograma, int minutos) => Escalar(
            "UPDATE dbo.Odontogramas SET fecha_registro = DATEADD(MINUTE, -@m, dbo.fn_ahora_costa_rica()) WHERE id_odontograma = @id; SELECT @@ROWCOUNT",
            ("@m", minutos), ("@id", idOdontograma));

        // Formato compacto "diente:cara:estado:situacion;..." (cara vacía = diente completo)
        public static List<OdontogramaMarca> Marcas(string texto) =>
            texto.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(m => m.Split(':'))
                .Select(p => new OdontogramaMarca
                {
                    NumeroDiente = int.Parse(p[0]),
                    Cara = p[1].Length == 0 ? null : p[1],
                    CodigoEstado = p[2],
                    Situacion = p[3]
                })
                .ToList();
    }
}
