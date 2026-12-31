using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migraciones 008 y 009: franjas de atención de los doctores, sin traslapes el mismo día.
    // La regla está en sp_guardar_horario_doctor, por eso se prueba contra la base temporal.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class HorariosDoctorTests
    {
        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly HorarioDoctorADORepository _repo;

        public HorariosDoctorTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
            _repo = new HorarioDoctorADORepository(_datos.Configuracion(), NullLogger<HorarioDoctorADORepository>.Instance);
        }

        private static HorarioDoctor Franja(int doctor, string inicio, string fin, DayOfWeek dia = DayOfWeek.Monday) => new()
        {
            Doctor_id = doctor,
            Dia_semana = dia,
            Hora_inicio = TimeSpan.Parse(inicio),
            Hora_fin = TimeSpan.Parse(fin)
        };

        private int Crear(int doctor, string inicio, string fin, DayOfWeek dia = DayOfWeek.Monday)
        {
            Assert.Equal(ResultadoHorario.Ok, _repo.Guardar(Franja(doctor, inicio, fin, dia), out var id));
            Assert.True(id > 0);
            return id;
        }

        private int EnBitacora(string operacion, int id, string detalle) => _datos.Escalar(
            "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'HorariosDoctor' " +
            "AND tipoOperacion = @o AND id_registro_afectado = @id AND detalle LIKE '%' + @d + '%'",
            ("@o", operacion), ("@id", id), ("@d", detalle));

        [HechoIntegracion]
        public void Guardar_FranjaValida_SeGuardaYQuedaEnBitacora()
        {
            int doctor = _datos.CrearDoctor();
            var id = Crear(doctor, "08:00", "12:30", DayOfWeek.Saturday);

            var franja = Assert.Single(_repo.ListarPorDoctor(doctor));
            Assert.Equal(id, franja.Horario_id);
            Assert.Equal(doctor, franja.Doctor_id);
            Assert.Equal(DayOfWeek.Saturday, franja.Dia_semana);
            Assert.Equal(new TimeSpan(8, 0, 0), franja.Hora_inicio);
            Assert.Equal(new TimeSpan(12, 30, 0), franja.Hora_fin);
            Assert.Equal(1, EnBitacora("INSERT", id, "08:00-12:30"));
        }

        [TeoriaIntegracion]
        [InlineData("11:00", "15:00")]  // empieza dentro de la otra
        [InlineData("07:00", "08:01")]  // termina dentro de la otra
        [InlineData("09:00", "10:00")]  // contenida en la otra
        [InlineData("07:00", "13:00")]  // contiene a la otra
        [InlineData("08:00", "12:00")]  // igual
        [InlineData("08:00", "09:00")]  // misma hora de inicio
        public void Guardar_Traslape_SeRechaza(string inicio, string fin)
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, "08:00", "12:00");

            Assert.Equal(ResultadoHorario.Traslape, _repo.Guardar(Franja(doctor, inicio, fin), out var id));
            Assert.Equal(0, id);
            Assert.Single(_repo.ListarPorDoctor(doctor));
        }

        [TeoriaIntegracion]
        [InlineData("12:00", "13:00")]  // empieza justo cuando termina la otra
        [InlineData("07:00", "08:00")]  // termina justo cuando empieza la otra
        public void Guardar_FranjasQueSoloSeTocan_SePermiten(string inicio, string fin)
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, "08:00", "12:00");
            Crear(doctor, inicio, fin);
        }

        [HechoIntegracion]
        public void Guardar_MismasHorasEnOtroDiaOConOtroDoctor_SePermiten()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, "08:00", "12:00");
            Crear(doctor, "08:00", "12:00", DayOfWeek.Tuesday);
            Crear(_datos.CrearDoctor(), "08:00", "12:00");
        }

        [HechoIntegracion]
        public void Guardar_DoctorInexistente_SeRechaza()
        {
            Assert.Equal(ResultadoHorario.DoctorNoDisponible, _repo.Guardar(Franja(-1, "08:00", "12:00"), out var id));
            Assert.Equal(0, id);
        }

        [HechoIntegracion]
        public void Guardar_DoctorInactivo_SeRechaza()
        {
            int doctor = _datos.CrearDoctor();
            _datos.Escalar("UPDATE dbo.Doctores SET activo = 0 WHERE id_doctor = @d; SELECT @@ROWCOUNT", ("@d", doctor));

            Assert.Equal(ResultadoHorario.DoctorNoDisponible, _repo.Guardar(Franja(doctor, "08:00", "12:00"), out _));
        }

        [TeoriaIntegracion]
        [InlineData("12:00", "08:00", DayOfWeek.Monday)]
        [InlineData("08:00", "08:00", DayOfWeek.Monday)]
        [InlineData("08:00", "1.00:00", DayOfWeek.Monday)]  // 24 horas: no cabe en TIME
        [InlineData("08:00", "12:00", (DayOfWeek)7)]
        [InlineData("08:00", "12:00", (DayOfWeek)(-1))]
        public void Guardar_DiaUHorasInvalidos_SeRechaza(string inicio, string fin, DayOfWeek dia)
        {
            Assert.Equal(ResultadoHorario.DatosInvalidos,
                _repo.Guardar(Franja(_datos.CrearDoctor(), inicio, fin, dia), out _));
        }

        [HechoIntegracion]
        public async Task Guardar_Simultaneo_SoloSeCreaUnaFranja()
        {
            int doctor = _datos.CrearDoctor();
            // Horas de inicio distintas: no las detiene UQ_HorariosDoctor_franja, solo la regla de traslape
            var resultados = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
                Task.Run(() => _repo.Guardar(Franja(doctor, $"08:{i:00}", "12:00"), out _))));

            Assert.Equal(1, resultados.Count(r => r == ResultadoHorario.Ok));
            Assert.Equal(7, resultados.Count(r => r == ResultadoHorario.Traslape));
        }

        [HechoIntegracion]
        public void Listar_OrdenaDeLunesADomingoYPorHora()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, "08:00", "12:00", DayOfWeek.Sunday);
            Crear(doctor, "13:00", "17:00", DayOfWeek.Monday);
            Crear(doctor, "08:00", "12:00", DayOfWeek.Saturday);
            Crear(doctor, "08:00", "12:00", DayOfWeek.Monday);

            Assert.Equal(
                new[] { (DayOfWeek.Monday, 8), (DayOfWeek.Monday, 13), (DayOfWeek.Saturday, 8), (DayOfWeek.Sunday, 8) },
                _repo.ListarPorDoctor(doctor).Select(f => (f.Dia_semana, f.Hora_inicio.Hours)));
        }

        [HechoIntegracion]
        public void Eliminar_BorraSoloEsaFranjaYLiberaElHorario()
        {
            int doctor = _datos.CrearDoctor();
            var id = Crear(doctor, "08:00", "12:00");
            var otra = Crear(doctor, "13:00", "17:00");

            Assert.Equal(ResultadoHorario.Ok, _repo.Eliminar(id));
            Assert.Equal(otra, Assert.Single(_repo.ListarPorDoctor(doctor)).Horario_id);
            Assert.Equal(1, EnBitacora("DELETE", id, $"Doctor={doctor}, Día=1, Horas=08:00-12:00"));

            Assert.Equal(ResultadoHorario.NoEncontrada, _repo.Eliminar(id));
            Crear(doctor, "09:00", "13:00");
        }

        [HechoIntegracion]
        public void Migraciones008Y009_SePuedenEjecutarDosVeces_SinPerderDatos()
        {
            int doctor = _datos.CrearDoctor();
            Crear(doctor, "08:00", "12:00");

            foreach (var ruta in BaseDatosTemporalFixture.RutasMigraciones()
                         .Where(r => Path.GetFileName(r).StartsWith("008_") || Path.GetFileName(r).StartsWith("009_")))
                _bd.AplicarScript(ruta);

            Assert.Single(_repo.ListarPorDoctor(doctor));
            Assert.Equal(ResultadoHorario.Traslape, _repo.Guardar(Franja(doctor, "11:00", "15:00"), out _));
        }
    }

    // Sin base de datos: mensajes para el usuario
    public class ResultadoHorarioMensajesTests
    {
        [Fact]
        public void Traslape_TieneMensajeClaro() =>
            Assert.Contains("se traslapa con otra franja", ResultadoHorarioMensajes.Mensaje(ResultadoHorario.Traslape));

        [Fact]
        public void CadaResultado_TieneSuPropioMensaje()
        {
            var mensajes = Enum.GetValues<ResultadoHorario>().Select(ResultadoHorarioMensajes.Mensaje).ToList();
            Assert.Equal(mensajes.Count, mensajes.Distinct().Count());
        }
    }
}
