using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migración 007: duración de las citas, sin traslapes (por doctor y por paciente) y sin
    // citas nuevas en el pasado. Cada prueba crea su propio doctor y paciente.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class AgendaCitasTests
    {
        private readonly DatosPrueba _datos;
        private readonly CitaADORepository _repo;

        // Mañana a las 9:00 (hora de Costa Rica): siempre en el futuro
        private static readonly DateTime Nueve = HoraCostaRica.Hoy.AddDays(1).AddHours(9);

        public AgendaCitasTests(BaseDatosTemporalFixture bd)
        {
            _datos = new DatosPrueba(bd);
            _repo = new CitaADORepository(_datos.Configuracion(), NullLogger<CitaADORepository>.Instance);
        }

        private static Cita Cita(int paciente, int doctor, DateTime inicio, int? duracion = 30, string estado = "programada") => new()
        {
            Paciente_id = paciente,
            Doctor_id = doctor,
            Fecha_hora = inicio,
            Duracion_minutos = duracion,
            Motivo = "Control",
            Estado = estado
        };

        private int Crear(int paciente, int doctor, DateTime inicio, int duracion = 30, string estado = "programada")
        {
            Assert.Equal(ResultadoCita.Ok, _repo.Guardar(Cita(paciente, doctor, inicio, duracion, estado), out var id));
            Assert.True(id > 0);
            return id;
        }

        [HechoIntegracion]
        public void Guardar_DevuelveElIdNuevoYLaDuracion()
        {
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            var id = Crear(paciente, doctor, Nueve, 45);

            var cita = _repo.GetById(id)!;
            Assert.Equal(45, cita.Duracion_minutos);
            Assert.Equal(Nueve.AddMinutes(45), cita.Fecha_fin);
        }

        [HechoIntegracion]
        public void Guardar_SinDuracion_UsaTreintaMinutos()
        {
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            Assert.Equal(ResultadoCita.Ok, _repo.Guardar(Cita(paciente, doctor, Nueve, duracion: null), out var id));
            Assert.Equal(30, _repo.GetById(id)!.Duracion_minutos);
        }

        [TeoriaIntegracion]
        [InlineData(0, 30)]     // misma hora
        [InlineData(15, 30)]    // empieza a la mitad de la otra
        [InlineData(-15, 30)]   // termina a la mitad de la otra
        [InlineData(-30, 120)]  // la contiene
        public void MismoDoctor_Traslape_SeRechaza(int desfase, int duracion)
        {
            int doctor = _datos.CrearDoctor();
            Crear(_datos.CrearPaciente(), doctor, Nueve, 30);

            var resultado = _repo.Guardar(Cita(_datos.CrearPaciente(), doctor, Nueve.AddMinutes(desfase), duracion), out var id);
            Assert.Equal(ResultadoCita.TraslapeDoctor, resultado);
            Assert.Equal(0, id);
        }

        [TeoriaIntegracion]
        [InlineData(30)]   // empieza justo cuando termina la otra
        [InlineData(-30)]  // termina justo cuando empieza la otra
        public void MismoDoctor_CitasSeguidas_SePermiten(int desfase)
        {
            int doctor = _datos.CrearDoctor();
            Crear(_datos.CrearPaciente(), doctor, Nueve, 30);
            Crear(_datos.CrearPaciente(), doctor, Nueve.AddMinutes(desfase), 30);
        }

        [TeoriaIntegracion]
        [InlineData("cancelada")]
        [InlineData("completada")]
        public void CitaInactiva_NoOcupaElHorario(string estado)
        {
            int doctor = _datos.CrearDoctor();
            var id = Crear(_datos.CrearPaciente(), doctor, Nueve, 30);
            Assert.Equal(ResultadoCita.Ok, _repo.CambiarEstadoCita(id, estado));

            Crear(_datos.CrearPaciente(), doctor, Nueve, 30);
        }

        [HechoIntegracion]
        public void MismoPaciente_ConOtroDoctor_SeRechaza()
        {
            int paciente = _datos.CrearPaciente();
            Crear(paciente, _datos.CrearDoctor(), Nueve, 60);

            Assert.Equal(ResultadoCita.TraslapePaciente,
                _repo.Guardar(Cita(paciente, _datos.CrearDoctor(), Nueve.AddMinutes(30)), out _));
        }

        [HechoIntegracion]
        public void Guardar_EnElPasado_SeRechaza()
        {
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            Assert.Equal(ResultadoCita.FechaEnElPasado,
                _repo.Guardar(Cita(paciente, doctor, HoraCostaRica.Ahora.AddMinutes(-5)), out _));
        }

        [TeoriaIntegracion]
        [InlineData(10)]
        [InlineData(300)]
        public void Guardar_DuracionFueraDeRango_SeRechaza(int duracion)
        {
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            Assert.Equal(ResultadoCita.DuracionInvalida,
                _repo.Guardar(Cita(paciente, doctor, Nueve, duracion), out _));
        }

        [HechoIntegracion]
        public void CitaVieja_SePuedeEditarSuEstado()
        {
            // Una cita de ayer (insertada directamente, como las que ya existían) se marca completada
            int paciente = _datos.CrearPaciente();
            var id = _datos.CrearCita(paciente, HoraCostaRica.Hoy.AddDays(-1).AddHours(10));
            Assert.Equal(ResultadoCita.Ok, _repo.CambiarEstadoCita(id, "programada"));

            var cita = _repo.GetById(id)!;
            cita.Estado = "completada";
            cita.Duracion_minutos = null; // conservar la duración
            Assert.Equal(ResultadoCita.Ok, _repo.Actualizar(cita));
            Assert.Equal("completada", _repo.GetById(id)!.Estado);
        }

        [HechoIntegracion]
        public void CitaVieja_NoSePuedeMoverAOtraFechaPasada()
        {
            int paciente = _datos.CrearPaciente();
            var id = _datos.CrearCita(paciente, HoraCostaRica.Hoy.AddDays(-1).AddHours(10));

            var cita = _repo.GetById(id)!;
            cita.Fecha_hora = cita.Fecha_hora.AddHours(-2);
            Assert.Equal(ResultadoCita.FechaEnElPasado, _repo.Actualizar(cita));

            cita.Fecha_hora = Nueve; // al futuro sí
            Assert.Equal(ResultadoCita.Ok, _repo.Actualizar(cita));
        }

        [HechoIntegracion]
        public void Actualizar_HaciaUnHorarioOcupado_SeRechaza()
        {
            int doctor = _datos.CrearDoctor();
            Crear(_datos.CrearPaciente(), doctor, Nueve, 30);
            var id = Crear(_datos.CrearPaciente(), doctor, Nueve.AddHours(1), 30);

            var cita = _repo.GetById(id)!;
            cita.Fecha_hora = Nueve.AddMinutes(15);
            Assert.Equal(ResultadoCita.TraslapeDoctor, _repo.Actualizar(cita));

            // Alargar la duración hasta chocar también cuenta
            cita = _repo.GetById(id)!;
            cita.Fecha_hora = Nueve.AddMinutes(30);
            cita.Duracion_minutos = 30;
            Assert.Equal(ResultadoCita.Ok, _repo.Actualizar(cita));
            cita.Fecha_hora = Nueve.AddMinutes(45);
            Assert.Equal(ResultadoCita.Ok, _repo.Actualizar(cita));
            cita.Fecha_hora = Nueve.AddMinutes(-30);
            cita.Duracion_minutos = 45;
            Assert.Equal(ResultadoCita.TraslapeDoctor, _repo.Actualizar(cita));
        }

        [HechoIntegracion]
        public void Actualizar_SinCambiarElHorario_NoSeRevisaElTraslape()
        {
            // Dos citas que ya se traslapaban antes de la migración siguen pudiendo editarse
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            var primera = Crear(paciente, doctor, Nueve, 30);
            var segunda = _datos.Escalar(
                "INSERT INTO dbo.Citas (id_paciente, id_doctor, fecha_hora, motivo, estado) OUTPUT inserted.id_cita " +
                "VALUES (@p, @d, @f, 'Control', 'programada')",
                ("@p", _datos.CrearPaciente()), ("@d", doctor), ("@f", Nueve.AddMinutes(10)));

            var cita = _repo.GetById(segunda)!;
            cita.Motivo = "Control y limpieza";
            Assert.Equal(ResultadoCita.Ok, _repo.Actualizar(cita));
            Assert.NotEqual(primera, segunda);
        }

        [HechoIntegracion]
        public void Reactivar_CitaCuyoHorarioYaSeOcupo_SeRechaza()
        {
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            var cancelada = Crear(paciente, doctor, Nueve, 30);
            Assert.Equal(ResultadoCita.Ok, _repo.CambiarEstadoCita(cancelada, "cancelada"));
            Crear(_datos.CrearPaciente(), doctor, Nueve, 30);

            Assert.Equal(ResultadoCita.TraslapeDoctor, _repo.CambiarEstadoCita(cancelada, "programada"));

            var cita = _repo.GetById(cancelada)!;
            cita.Estado = "programada";
            Assert.Equal(ResultadoCita.TraslapeDoctor, _repo.Actualizar(cita));
        }

        [HechoIntegracion]
        public void VerificarDisponibilidad_UsaLaDuracion()
        {
            int doctor = _datos.CrearDoctor();
            Crear(_datos.CrearPaciente(), doctor, Nueve, 30);

            Assert.False(_repo.VerificarDisponibilidadDoctor(doctor, Nueve.AddMinutes(-15)));
            Assert.True(_repo.VerificarDisponibilidadDoctor(doctor, Nueve.AddMinutes(30)));
            Assert.True(_repo.VerificarDisponibilidadDoctor(doctor, Nueve.AddMinutes(-30)));
            Assert.False(_repo.VerificarDisponibilidadDoctor(doctor, Nueve.AddMinutes(-30), duracionMinutos: 45));
        }

        [HechoIntegracion]
        public void Bitacora_RegistraLaCitaNueva()
        {
            int paciente = _datos.CrearPaciente(), doctor = _datos.CrearDoctor();
            var id = Crear(paciente, doctor, Nueve, 60);

            Assert.Equal(1, _datos.Escalar(
                "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'Citas' AND id_registro_afectado = @id AND tipoOperacion = 'INSERT'",
                ("@id", id)));
        }
    }
}
