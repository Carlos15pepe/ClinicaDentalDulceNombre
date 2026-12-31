using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migraciones 008 y 010: bloqueos de los doctores y de toda la clínica.
    // Los de la clínica los ven todos los doctores: cada prueba usa un año distinto (2050-2059).
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class BloqueosDoctorTests
    {
        private static readonly DateTime Dia = new(2035, 7, 10);

        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly BloqueoDoctorADORepository _repo;

        public BloqueosDoctorTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
            _repo = new BloqueoDoctorADORepository(_datos.Configuracion(), NullLogger<BloqueoDoctorADORepository>.Instance);
        }

        private static BloqueoDoctor Bloqueo(int? doctor, DateTime inicio, DateTime fin, string? motivo = "Vacaciones") =>
            new() { Doctor_id = doctor, Fecha_hora_inicio = inicio, Fecha_hora_fin = fin, Motivo = motivo };

        private int Crear(int? doctor, DateTime inicio, DateTime fin, string motivo = "Vacaciones")
        {
            Assert.Equal(ResultadoBloqueo.Ok, _repo.Guardar(Bloqueo(doctor, inicio, fin, motivo), out var id));
            Assert.True(id > 0);
            return id;
        }

        private List<BloqueoDoctor> Propios(int doctor) => _repo.ListarPorDoctor(doctor).Where(b => b.Doctor_id == doctor).ToList();

        private int EnBitacora(string operacion, int id, string detalle) => _datos.Escalar(
            "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'BloqueosDoctor' " +
            "AND tipoOperacion = @o AND id_registro_afectado = @id AND detalle LIKE '%' + @d + '%'",
            ("@o", operacion), ("@id", id), ("@d", detalle));

        [HechoIntegracion]
        public void Guardar_Valido_QuitaEspaciosYQuedaEnBitacoraSinElMotivo()
        {
            int doctor = _datos.CrearDoctor();
            var id = Crear(doctor, Dia.AddHours(12), Dia.AddHours(13), "  Almuerzo  ");

            var bloqueo = Assert.Single(Propios(doctor));
            Assert.Equal((id, Dia.AddHours(12), Dia.AddHours(13), "Almuerzo", false),
                (bloqueo.Bloqueo_id, bloqueo.Fecha_hora_inicio, bloqueo.Fecha_hora_fin, bloqueo.Motivo, bloqueo.Finalizado));
            Assert.Equal(1, EnBitacora("INSERT", id, $"Doctor={doctor}, Inicio=10/07/2035 12:00, Fin=10/07/2035 13:00"));
            Assert.Equal(0, EnBitacora("INSERT", id, "Almuerzo"));
        }

        [TeoriaIntegracion]
        [InlineData(11, 15)]  // empieza dentro del otro
        [InlineData(7, 9)]    // termina dentro del otro
        [InlineData(9, 10)]   // contenido
        [InlineData(7, 13)]   // lo contiene
        [InlineData(8, 12)]   // igual
        public void Guardar_Traslape_SeRechaza(int inicio, int fin)
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, Dia.AddHours(8), Dia.AddHours(12));

            Assert.Equal(ResultadoBloqueo.Traslape, _repo.Guardar(Bloqueo(doctor, Dia.AddHours(inicio), Dia.AddHours(fin)), out var id));
            Assert.Equal(0, id);
            Assert.Single(Propios(doctor));
        }

        [HechoIntegracion]
        public void Guardar_SeguidosUOtroDoctor_SePermiten()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, Dia.AddHours(8), Dia.AddHours(12));
            Crear(doctor, Dia.AddHours(12), Dia.AddHours(13));
            Crear(doctor, Dia.AddHours(7), Dia.AddHours(8));
            Crear(_datos.CrearDoctor(), Dia.AddHours(8), Dia.AddHours(12));
        }

        [HechoIntegracion]
        public void Guardar_DeLaClinica_SoloSeComparaConLosDeLaClinica()
        {
            var feriado = new DateTime(2050, 9, 15);
            int doctor = _datos.CrearDoctor();
            Crear(doctor, feriado.AddDays(-3), feriado.AddDays(3));   // vacaciones que incluyen el feriado
            Crear(null, feriado, feriado.AddDays(1), "Feriado");
            Crear(_datos.CrearDoctor(), feriado, feriado.AddDays(2));

            Assert.Equal(ResultadoBloqueo.Traslape, _repo.Guardar(Bloqueo(null, feriado.AddHours(8), feriado.AddHours(9)), out _));
        }

        [HechoIntegracion]
        public void Guardar_DoctorInexistenteOInactivo_SeRechaza()
        {
            int inactivo = _datos.CrearDoctor();
            _datos.Escalar("UPDATE dbo.Doctores SET activo = 0 WHERE id_doctor = @d; SELECT @@ROWCOUNT", ("@d", inactivo));

            Assert.Equal(ResultadoBloqueo.DoctorNoDisponible, _repo.Guardar(Bloqueo(-1, Dia, Dia.AddDays(1)), out _));
            Assert.Equal(ResultadoBloqueo.DoctorNoDisponible, _repo.Guardar(Bloqueo(inactivo, Dia, Dia.AddDays(1)), out _));
        }

        [TeoriaIntegracion]
        [InlineData(-1)]
        [InlineData(0)]
        public void Guardar_FechasInvertidasOIguales_SeRechaza(int horas) =>
            Assert.Equal(ResultadoBloqueo.FechasInvalidas,
                _repo.Guardar(Bloqueo(_datos.CrearDoctor(), Dia, Dia.AddHours(horas)), out _));

        [HechoIntegracion]
        public void Guardar_MotivoVacioODemasiadoLargo_SeRechaza()
        {
            int doctor = _datos.CrearDoctor();
            foreach (var motivo in new[] { null, "", "   ", new string('x', 201) })
                Assert.Equal(ResultadoBloqueo.MotivoInvalido, _repo.Guardar(Bloqueo(doctor, Dia, Dia.AddDays(1), motivo), out _));
            Crear(doctor, Dia, Dia.AddDays(1), new string('x', 200));
        }

        [TeoriaIntegracion]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Guardar_Simultaneo_SoloSeCreaUno(bool clinica)
        {
            int? doctor = clinica ? null : _datos.CrearDoctor();
            var inicio = new DateTime(2051, 1, 1);
            var resultados = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
                Task.Run(() => _repo.Guardar(Bloqueo(doctor, inicio.AddMinutes(i), inicio.AddDays(1)), out _))));

            Assert.Equal(1, resultados.Count(r => r == ResultadoBloqueo.Ok));
            Assert.Equal(7, resultados.Count(r => r == ResultadoBloqueo.Traslape));
        }

        [HechoIntegracion]
        public void Listar_IncluyeLosDeLaClinica_DelMasProximoAlMasLejano_YAlFinalLosFinalizados()
        {
            int doctor = _datos.CrearDoctor();
            var hoy = HoraCostaRica.Hoy;
            var lejano = Crear(doctor, new(2053, 1, 1), new(2053, 1, 2));
            var clinica = Crear(null, new(2052, 1, 1), new(2052, 1, 2), "Feriado");
            var antiguo = Crear(doctor, hoy.AddDays(-30), hoy.AddDays(-29));
            var proximo = Crear(doctor, hoy.AddDays(5), hoy.AddDays(6));
            var reciente = Crear(doctor, hoy.AddDays(-10), hoy.AddDays(-9));
            var vigente = Crear(doctor, hoy.AddDays(-1), hoy.AddDays(2));
            var ajeno = Crear(_datos.CrearDoctor(), hoy.AddDays(5), hoy.AddDays(6));

            var esperados = new[] { vigente, proximo, clinica, lejano, reciente, antiguo };
            var lista = _repo.ListarPorDoctor(doctor);
            Assert.Equal(esperados, lista.Select(b => b.Bloqueo_id).Where(esperados.Contains));
            Assert.DoesNotContain(lista, b => b.Bloqueo_id == ajeno);
            Assert.Equal(new[] { reciente, antiguo }, lista.Where(b => b.Finalizado).Select(b => b.Bloqueo_id).Where(esperados.Contains));
        }

        [HechoIntegracion]
        public void Eliminar_BorraYQuedaEnBitacora()
        {
            int doctor = _datos.CrearDoctor();
            var propio = Crear(doctor, Dia, Dia.AddDays(1));
            var clinica = Crear(null, new(2054, 1, 1), new(2054, 1, 2), "Feriado");

            Assert.Equal(ResultadoBloqueo.Ok, _repo.Eliminar(propio));
            Assert.Equal(ResultadoBloqueo.Ok, _repo.Eliminar(clinica));

            Assert.Equal(1, EnBitacora("DELETE", propio, $"Doctor={doctor}, Inicio=10/07/2035 00:00"));
            Assert.Equal(1, EnBitacora("DELETE", clinica, "Doctor=toda la clínica, Inicio=01/01/2054 00:00"));
            Assert.Empty(Propios(doctor));
            Assert.Equal(ResultadoBloqueo.NoEncontrado, _repo.Eliminar(propio));
        }

        [HechoIntegracion]
        public void Migracion010_SePuedeEjecutarDosVeces_SinPerderDatos()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, Dia, Dia.AddDays(1));

            _bd.AplicarScript(BaseDatosTemporalFixture.RutasMigraciones().Single(r => Path.GetFileName(r).StartsWith("010_")));

            Assert.Single(Propios(doctor));
            Assert.Equal(ResultadoBloqueo.Traslape, _repo.Guardar(Bloqueo(doctor, Dia, Dia.AddDays(1)), out _));
        }
    }

    // Sin base de datos: mensajes para el usuario
    public class ResultadoBloqueoMensajesTests
    {
        [Fact]
        public void CadaResultado_TieneSuPropioMensaje()
        {
            var mensajes = Enum.GetValues<ResultadoBloqueo>().Select(r => ResultadoBloqueoMensajes.Mensaje(r)).ToList();
            Assert.Equal(mensajes.Count, mensajes.Distinct().Count());
        }
    }
}
