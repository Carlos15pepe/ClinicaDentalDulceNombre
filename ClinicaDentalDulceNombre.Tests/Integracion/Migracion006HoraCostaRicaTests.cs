using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migración 006 (tarea 1.4): la base calcula la hora de Costa Rica con dbo.fn_ahora_costa_rica()
    // en lugar de GETDATE(), en los valores por defecto, en los procedimientos y en la bitácora.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class Migracion006HoraCostaRicaTests
    {
        private static readonly TimeSpan Tolerancia = TimeSpan.FromMinutes(1);

        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;

        public Migracion006HoraCostaRicaTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
        }

        private object? Valor(string sql, params (string Nombre, object Valor)[] parametros)
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(sql, conexion);
            foreach (var (nombre, valor) in parametros) cmd.Parameters.AddWithValue(nombre, valor);
            return cmd.ExecuteScalar();
        }

        private static void EsHoraDeCostaRica(object? valor)
        {
            var fecha = Assert.IsType<DateTime>(valor);
            Assert.InRange((fecha - HoraCostaRica.Ahora).Duration(), TimeSpan.Zero, Tolerancia);
        }

        [HechoIntegracion]
        public void Funcion_DevuelveUtcMenosSeisHoras()
        {
            EsHoraDeCostaRica(Valor("SELECT dbo.fn_ahora_costa_rica()"));
        }

        [TeoriaIntegracion]
        [InlineData("AyudaFAQ", "fecha_creacion")]
        [InlineData("BitacoraMovimientos", "fecha_movimiento")]
        [InlineData("ContactoSoporte", "fecha_contacto")]
        [InlineData("Diagnosticos", "fecha_diagnostico")]
        [InlineData("RecuperacionPassword", "fecha_creacion")]
        [InlineData("VersionInfo", "fecha_creacion")]
        [InlineData("Odontogramas", "fecha_registro")]
        public void ValorPorDefecto_UsaLaFuncion(string tabla, string columna)
        {
            var definicion = Valor(
                "SELECT dc.definition FROM sys.default_constraints dc " +
                "JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id " +
                "WHERE dc.parent_object_id = OBJECT_ID(@t) AND c.name = @c",
                ("@t", "dbo." + tabla), ("@c", columna)) as string;

            Assert.NotNull(definicion);
            Assert.Contains("fn_ahora_costa_rica", definicion);
        }

        // Ningún procedimiento ni función de la base usa GETDATE(), salvo los de tokens que solo usa
        // AuthRepository (no está en uso; AuthController guarda los tokens en UTC)
        [HechoIntegracion]
        public void Procedimientos_NoUsanGetDate()
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(
                "SELECT OBJECT_NAME(object_id) FROM sys.sql_modules " +
                "WHERE definition LIKE '%GETDATE()%' " +
                "AND OBJECT_NAME(object_id) NOT IN ('sp_guardar_token_recuperacion', 'sp_verificar_token_recuperacion') " +
                "ORDER BY 1", conexion);
            var objetos = new List<string>();
            using (var lector = cmd.ExecuteReader())
                while (lector.Read()) objetos.Add(lector.GetString(0));

            Assert.Empty(objetos);
        }

        [TeoriaIntegracion]
        [InlineData("sp_guardar_diagnostico")]
        [InlineData("sp_actualizar_diagnostico")]
        [InlineData("sp_guardar_contacto_soporte")]
        public void ProcedimientosModificados_TienenMensajeDeError(string procedimiento)
        {
            var cantidad = Valor(
                "SELECT COUNT(*) FROM sys.parameters WHERE object_id = OBJECT_ID(@p) AND name = '@p_mensaje_error' AND is_output = 1",
                ("@p", "dbo." + procedimiento));

            Assert.Equal(1, cantidad);
        }

        [HechoIntegracion]
        public void Diagnostico_SeGuardaConLaHoraDeCostaRica_YLaBitacoraTambien()
        {
            var repo = new DiagnosticoADORepository(_datos.Configuracion(), NullLogger<DiagnosticoADORepository>.Instance);
            var idPaciente = _datos.CrearPaciente();
            var idCita = _datos.CrearCita(idPaciente, new DateTime(2026, 12, 1, 9, 0, 0));
            var idDoctor = _datos.Escalar("SELECT id_doctor FROM dbo.Citas WHERE id_cita = @c", ("@c", idCita));

            var id = repo.Insert(new Diagnostico { IdCita = idCita, IdPaciente = idPaciente, IdDoctor = idDoctor, Comentario = "Hora CR" });

            Assert.True(id > 1);
            EsHoraDeCostaRica(Valor("SELECT fecha_diagnostico FROM dbo.Diagnosticos WHERE id_diagnostico = @id", ("@id", id)));
            EsHoraDeCostaRica(Valor(
                "SELECT TOP 1 fecha_movimiento FROM dbo.BitacoraMovimientos WHERE id_registro_afectado = @id AND nombre_tabla = 'diagnostico' " +
                "ORDER BY id_bitacora DESC", ("@id", id)));
        }

        [HechoIntegracion]
        public void Odontograma_FechaDeRegistroEnHoraDeCostaRica()
        {
            var repo = new OdontogramaADORepository(_datos.Configuracion(), NullLogger<OdontogramaADORepository>.Instance);
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");

            EsHoraDeCostaRica(Valor("SELECT fecha_registro FROM dbo.Odontogramas WHERE id_odontograma = @id", ("@id", r.IdOdontograma!)));
        }
    }
}
