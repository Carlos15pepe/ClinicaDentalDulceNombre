using ClinicaDentalDulceNombre.Data;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Database/demo/demo_odontograma.sql se ejecuta en la base temporal (nunca en bdClinicaDental):
    // en modo ensayo no deja nada y con @solo_simular = 0 crea un odontograma que pasa las reglas.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class DemoOdontogramaTests
    {
        private const string LineaEnsayo = "DECLARE @solo_simular   BIT = 1;";
        private const string LineaDiagnostico = "DECLARE @id_diagnostico INT = NULL;";

        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;

        public DemoOdontogramaTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
        }

        private static string LeerDemo() =>
            ScriptSql.LeerWindows1252(Path.Combine(BaseDatosTemporalFixture.RutaDatabase, "demo", "demo_odontograma.sql"));

        [HechoIntegracion]
        public void Demo_EnModoEnsayo_NoGuardaNada()
        {
            _datos.CrearDiagnostico(); // garantiza que haya un diagnóstico sin odontograma
            var antes = _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.Odontogramas");
            var bitacoraAntes = _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.BitacoraMovimientos");

            _bd.AplicarTexto(LeerDemo(), "demo_odontograma.sql");

            Assert.Equal(antes, _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.Odontogramas"));
            Assert.Equal(bitacoraAntes, _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.BitacoraMovimientos"));
        }

        [HechoIntegracion]
        public void Demo_ConSoloSimularEn0_CreaElOdontogramaDeEjemplo()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var script = LeerDemo();
            Assert.Contains(LineaEnsayo, script);
            Assert.Contains(LineaDiagnostico, script);

            _bd.AplicarTexto(script
                .Replace(LineaEnsayo, "DECLARE @solo_simular   BIT = 0;")
                .Replace(LineaDiagnostico, $"DECLARE @id_diagnostico INT = {idDiagnostico};"), "demo_odontograma.sql");

            var repo = new OdontogramaADORepository(_datos.Configuracion(), NullLogger<OdontogramaADORepository>.Instance);
            var o = repo.ObtenerPorDiagnostico(idDiagnostico);
            Assert.NotNull(o);
            Assert.Equal("P", o!.Denticion);
            Assert.Equal(13, o.Marcas.Count);
            Assert.Contains("demostración", o.Observaciones);
            Assert.Contains(o.Marcas, m => m.NumeroDiente == 16 && m.Cara == "O" && m.CodigoEstado == "CARIES" && m.Situacion == "P");
            Assert.Equal(1, _bd.EjecutarEscalar(
                $"SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'Odontogramas' AND id_registro_afectado = {o.IdOdontograma}"));
        }
    }
}
