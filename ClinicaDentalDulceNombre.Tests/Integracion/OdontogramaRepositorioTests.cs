using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // OdontogramaADORepository contra la base temporal (procedimientos reales de la migración 004)
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class OdontogramaRepositorioTests
    {
        private const string Usuario = "Dra. Ana Mora (Doctor, id 7)";

        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly LoggerEnMemoria<OdontogramaADORepository> _log = new();
        private readonly OdontogramaADORepository _repo;

        public OdontogramaRepositorioTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
            _repo = new OdontogramaADORepository(_datos.Configuracion(), _log);
        }

        private static List<OdontogramaMarca> Marcas(string texto) => DatosPrueba.Marcas(texto);

        // Filas de la bitácora del odontograma: (operación, detalle)
        private List<(string Operacion, string Detalle)> Bitacora(int idOdontograma)
        {
            var filas = new List<(string, string)>();
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(
                "SELECT tipoOperacion, CAST(detalle AS VARCHAR(MAX)) FROM dbo.BitacoraMovimientos " +
                "WHERE nombre_tabla = @t AND id_registro_afectado = @id ORDER BY id_bitacora", conexion);
            cmd.Parameters.AddWithValue("@t", OdontogramaADORepository.NombreTablaBitacora);
            cmd.Parameters.AddWithValue("@id", idOdontograma);
            using var lector = cmd.ExecuteReader();
            while (lector.Read()) filas.Add((lector.GetString(0), lector.GetString(1)));
            return filas;
        }

        private int FilasBitacoraDelDiagnostico(int idDiagnostico) => _datos.Escalar(
            "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = @t AND CAST(detalle AS VARCHAR(MAX)) LIKE @d",
            ("@t", OdontogramaADORepository.NombreTablaBitacora), ("@d", $"%diagnóstico {idDiagnostico}:%"));

        // ---------- Guardar ----------

        [HechoIntegracion]
        public void Guardar_Crea_DevuelveIdYRegistraQuienGuardoEnLaBitacora()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var marcas = Marcas("16:O:CARIES:P;16:M:OBTURACION:T;21::CORONA:T");

            var r = _repo.Guardar(idDiagnostico, "P", "Control en 6 meses", marcas, Usuario);

            Assert.Equal(ResultadoOdontograma.Creado, r.Resultado);
            Assert.True(r.Exito);
            Assert.NotNull(r.IdOdontograma);
            var bitacora = Assert.Single(Bitacora(r.IdOdontograma!.Value));
            Assert.Equal("INSERT", bitacora.Operacion);
            Assert.Equal(
                $"Odontograma {r.IdOdontograma} creado para el diagnóstico {idDiagnostico}: dentición permanente, " +
                $"3 marcas (1 por tratar, 2 tratadas). Guardado por: {Usuario}.",
                bitacora.Detalle);
            Assert.Empty(_log.Mensajes);
        }

        [HechoIntegracion]
        public void Guardar_Actualiza_RegistraUpdateEnLaBitacora()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var creado = _repo.Guardar(idDiagnostico, "P", null, Marcas("16:O:CARIES:P"), Usuario);

            var actualizado = _repo.Guardar(idDiagnostico, "M", null, Marcas("16:O:OBTURACION:T;55::CORONA:P"), "Dr. Luis Rojas (Doctor, id 9)");

            Assert.Equal(ResultadoOdontograma.Actualizado, actualizado.Resultado);
            Assert.Equal(creado.IdOdontograma, actualizado.IdOdontograma);
            var bitacora = Bitacora(creado.IdOdontograma!.Value);
            Assert.Equal(new[] { "INSERT", "UPDATE" }, bitacora.Select(b => b.Operacion));
            Assert.Contains("actualizado", bitacora[1].Detalle);
            Assert.Contains("dentición mixta, 2 marcas (1 por tratar, 1 tratadas)", bitacora[1].Detalle);
            Assert.EndsWith("Guardado por: Dr. Luis Rojas (Doctor, id 9).", bitacora[1].Detalle);
        }

        [HechoIntegracion]
        public void Guardar_SinUsuario_LoIndicaEnLaBitacora()
        {
            var r = _repo.Guardar(_datos.CrearDiagnostico(), "P", null, Array.Empty<OdontogramaMarca>(), "  ");

            Assert.EndsWith("Guardado por: (usuario desconocido).", Assert.Single(Bitacora(r.IdOdontograma!.Value)).Detalle);
        }

        [HechoIntegracion]
        public void Guardar_NormalizaNotasObservacionesYCarasVacias()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var marcas = new[]
            {
                new OdontogramaMarca { NumeroDiente = 16, Cara = "O", CodigoEstado = "CARIES", Situacion = "P", Nota = "  profunda " },
                new OdontogramaMarca { NumeroDiente = 21, Cara = "", CodigoEstado = "CORONA", Situacion = "T", Nota = "   " },
            };

            var r = _repo.Guardar(idDiagnostico, "P", "   ", marcas, Usuario);

            Assert.Equal(ResultadoOdontograma.Creado, r.Resultado);
            var o = _repo.ObtenerPorId(r.IdOdontograma!.Value)!;
            Assert.Null(o.Observaciones);
            Assert.Equal("profunda", o.Marcas.Single(m => m.NumeroDiente == 16).Nota);
            var corona = o.Marcas.Single(m => m.NumeroDiente == 21);
            Assert.Null(corona.Cara);
            Assert.Null(corona.Nota);
        }

        [HechoIntegracion]
        public void Guardar_PlazoVencido_NoCambiaNadaNiEscribeBitacora()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var creado = _repo.Guardar(idDiagnostico, "P", null, Marcas("16:O:CARIES:P"), Usuario);
            _datos.EnvejecerOdontograma(creado.IdOdontograma!.Value, 24 * 60 + 1);

            var r = _repo.Guardar(idDiagnostico, "P", null, Marcas("16:O:OBTURACION:T"), Usuario);

            Assert.Equal(ResultadoOdontograma.PlazoVencido, r.Resultado);
            Assert.False(r.Exito);
            Assert.Null(r.IdOdontograma);
            Assert.Single(Bitacora(creado.IdOdontograma.Value));
            Assert.Equal("CARIES", _repo.ObtenerPorId(creado.IdOdontograma.Value)!.Marcas.Single().CodigoEstado);
            Assert.Contains(_log.Mensajes, m => m.Contains("devolvió -3"));
        }

        [TeoriaIntegracion]
        [InlineData("16:O:CARIES:T")]     // regla del procedimiento (situación fija)
        [InlineData("300::CORONA:T")]     // no cabe en TINYINT: se envía 0 y el procedimiento lo rechaza
        [InlineData("-5::CORONA:T")]
        public void Guardar_DatosInvalidos_DevuelveDatosInvalidosSinBitacora(string marcas)
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = _repo.Guardar(idDiagnostico, "P", null, Marcas(marcas), Usuario);

            Assert.Equal(ResultadoOdontograma.DatosInvalidos, r.Resultado);
            Assert.Null(_repo.ObtenerPorDiagnostico(idDiagnostico));
            Assert.Equal(0, FilasBitacoraDelDiagnostico(idDiagnostico));
        }

        [HechoIntegracion]
        public void Guardar_DiagnosticoInexistente_DevuelveDiagnosticoNoEncontrado()
        {
            var r = _repo.Guardar(int.MaxValue, "P", null, Marcas("16:O:CARIES:P"), Usuario);

            Assert.Equal(ResultadoOdontograma.DiagnosticoNoEncontrado, r.Resultado);
            Assert.Null(r.IdOdontograma);
        }

        [HechoIntegracion]
        public void Guardar_ErrorReal_DevuelveErrorYRegistraElDetalleSoloEnElLog()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            _bd.EjecutarEscalar(
                "CREATE TRIGGER dbo.tr_prueba_falla_repo_odontograma ON dbo.OdontogramaDetalle AFTER INSERT AS " +
                "THROW 50002, N'Falla provocada por la prueba del repositorio', 1;");
            try
            {
                var r = _repo.Guardar(idDiagnostico, "P", null, Marcas("16:O:CARIES:P"), Usuario);

                Assert.Equal(ResultadoOdontograma.Error, r.Resultado);
                Assert.Null(r.IdOdontograma);
                Assert.Contains(_log.Mensajes, m => Regex.IsMatch(m,
                    $@"^sp_guardar_odontograma devolvió -1 para el diagnóstico {idDiagnostico}: Error 50002 en (dbo\.)?tr_prueba_falla_repo_odontograma, línea \d+: Falla provocada por la prueba del repositorio$"));
                Assert.Equal(0, FilasBitacoraDelDiagnostico(idDiagnostico));
            }
            finally
            {
                _bd.EjecutarEscalar("DROP TRIGGER dbo.tr_prueba_falla_repo_odontograma;");
            }
        }

        // ---------- Obtener ----------

        [HechoIntegracion]
        public void ObtenerPorIdYPorDiagnostico_MapeanTodosLosCampos()
        {
            var idPaciente = _datos.CrearPaciente();
            var fechaCita = new DateTime(2026, 10, 5, 14, 30, 0);
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, fechaCita);
            var r = _repo.Guardar(idDiagnostico, "M", "Visible para el paciente",
                new[]
                {
                    new OdontogramaMarca { NumeroDiente = 16, Cara = "O", CodigoEstado = "CARIES", Situacion = "P", Nota = "profunda" },
                    new OdontogramaMarca { NumeroDiente = 55, CodigoEstado = "CORONA", Situacion = "T" },
                }, Usuario);

            var o = _repo.ObtenerPorId(r.IdOdontograma!.Value)!;

            Assert.Equal(r.IdOdontograma, o.IdOdontograma);
            Assert.Equal(idDiagnostico, o.IdDiagnostico);
            Assert.Equal("M", o.Denticion);
            Assert.Equal("Visible para el paciente", o.Observaciones);
            Assert.Null(o.FechaModificacion);
            Assert.True(o.Editable);
            Assert.Equal(o.FechaRegistro.AddHours(24), o.EditableHasta);
            Assert.True(OdontogramaHelper.EsEditable(o.FechaRegistro, DateTime.Now));
            Assert.Equal(fechaCita, o.FechaCita);
            Assert.Equal(idPaciente, o.IdPaciente);
            Assert.Equal(DatosPrueba.NombrePaciente, o.PacienteNombre);
            Assert.Equal(DatosPrueba.NombreDoctor, o.DoctorNombre);
            Assert.True(o.IdCita > 0 && o.IdDoctor > 0);
            Assert.Equal(new[] { (16, "O", "CARIES", "P", "profunda"), (55, (string?)null, "CORONA", "T", (string?)null) },
                o.Marcas.Select(m => (m.NumeroDiente, m.Cara, m.CodigoEstado, m.Situacion, m.Nota)));

            var porDiagnostico = _repo.ObtenerPorDiagnostico(idDiagnostico)!;
            Assert.Equal(o.IdOdontograma, porDiagnostico.IdOdontograma);
            Assert.Equal(o.Marcas.Count, porDiagnostico.Marcas.Count);
        }

        [HechoIntegracion]
        public void Obtener_FueraDePlazo_MarcaNoEditable()
        {
            var r = _repo.Guardar(_datos.CrearDiagnostico(), "P", null, Marcas("16:O:CARIES:P"), Usuario);
            _datos.EnvejecerOdontograma(r.IdOdontograma!.Value, 25 * 60);

            var o = _repo.ObtenerPorId(r.IdOdontograma.Value)!;

            Assert.False(o.Editable);
            Assert.True(o.EditableHasta < DateTime.Now);
        }

        [HechoIntegracion]
        public void Obtener_Inexistente_DevuelveNull()
        {
            Assert.Null(_repo.ObtenerPorId(int.MaxValue));
            Assert.Null(_repo.ObtenerPorDiagnostico(_datos.CrearDiagnostico()));
        }

        // ---------- historial y último ----------

        [HechoIntegracion]
        public void ListarPorPaciente_YObtenerUltimo_UsanLaFechaDeLaCita()
        {
            var idPaciente = _datos.CrearPaciente();
            var diagnosticoReciente = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 9, 1, 8, 0, 0));
            var diagnosticoAntiguo = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 3, 1, 8, 0, 0));
            var otroPaciente = _datos.CrearDiagnostico();

            // El de la cita reciente se registra primero
            var reciente = _repo.Guardar(diagnosticoReciente, "P", null, Marcas("16:O:CARIES:P;17:O:FRACTURA:P;21::CORONA:T"), Usuario);
            var antiguo = _repo.Guardar(diagnosticoAntiguo, "T", null, Marcas("55:O:OBTURACION:T"), Usuario);
            _repo.Guardar(otroPaciente, "P", null, Marcas("11:O:CARIES:P"), Usuario);

            var lista = _repo.ListarPorPaciente(idPaciente);

            Assert.Equal(new[] { reciente.IdOdontograma, antiguo.IdOdontograma }, lista.Select(o => (int?)o.IdOdontograma));
            Assert.Equal((diagnosticoReciente, new DateTime(2026, 9, 1, 8, 0, 0), "P", 2, 1, true),
                (lista[0].IdDiagnostico, lista[0].FechaCita, lista[0].Denticion, lista[0].MarcasPorTratar, lista[0].MarcasTratadas, lista[0].Editable));
            Assert.Equal(DatosPrueba.NombreDoctor, lista[0].DoctorNombre);
            Assert.Equal(("T", 0, 1), (lista[1].Denticion, lista[1].MarcasPorTratar, lista[1].MarcasTratadas));

            var ultimo = _repo.ObtenerUltimoDePaciente(idPaciente)!;
            Assert.Equal(reciente.IdOdontograma, ultimo.IdOdontograma);
            Assert.Equal(3, ultimo.Marcas.Count);

            // Al precargar el odontograma del diagnóstico reciente se excluye a sí mismo
            Assert.Equal(antiguo.IdOdontograma, _repo.ObtenerUltimoDePaciente(idPaciente, excluirDiagnostico: diagnosticoReciente)!.IdOdontograma);
        }

        [HechoIntegracion]
        public void ListarPorPaciente_SinOdontogramas_DevuelveVacioYUltimoNull()
        {
            var idPaciente = _datos.CrearPaciente();

            Assert.Empty(_repo.ListarPorPaciente(idPaciente));
            Assert.Null(_repo.ObtenerUltimoDePaciente(idPaciente));
        }

        // ---------- catálogo ----------

        [HechoIntegracion]
        public void ListarEstados_CoincideConOdontogramaHelper()
        {
            Assert.Equal(OdontogramaHelper.Estados, _repo.ListarEstados());
        }
    }
}
