using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migración 011: las citas respetan los horarios y los bloqueos, y aviso de citas afectadas.
    // Los bloqueos de la clínica afectan a todos los doctores: cada prueba usa su propio lunes de 2060.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class CitasHorariosBloqueosTests : IDisposable
    {
        private const int IdAdministrador = 999999;
        private const string MensajeFueraDeHorario = "El doctor no atiende a esa hora.";

        private static readonly DateTime Lunes = PrimerLunes(new DateTime(2060, 1, 1));

        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly CitaADORepository _citas;
        private readonly HorarioDoctorADORepository _horarios;
        private readonly BloqueoDoctorADORepository _bloqueos;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public CitasHorariosBloqueosTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
            var config = _datos.Configuracion();
            _citas = new CitaADORepository(config, NullLogger<CitaADORepository>.Instance);
            _horarios = new HorarioDoctorADORepository(config, NullLogger<HorarioDoctorADORepository>.Instance);
            _bloqueos = new BloqueoDoctorADORepository(config, NullLogger<BloqueoDoctorADORepository>.Instance);
            if (BaseDatosTemporalFixture.MotivoOmision is null)
            {
                _fabrica = new FabricaAppBaseTemporal(bd.CadenaConexion);
                _cliente = _fabrica.CrearCliente();
            }
        }

        public void Dispose()
        {
            _cliente?.Dispose();
            _fabrica?.Dispose();
        }

        private static DateTime PrimerLunes(DateTime desde)
        {
            while (desde.DayOfWeek != DayOfWeek.Monday) desde = desde.AddDays(1);
            return desde;
        }

        private static DateTime A(DateTime dia, string hora) => dia.Add(TimeSpan.Parse(hora));

        // Doctor que atiende los lunes de 8:00 a 12:00 y de 13:00 a 17:00
        private int DoctorConHorario()
        {
            int doctor = _datos.CrearDoctor();
            foreach (var (inicio, fin) in new[] { (8, 12), (13, 17) })
                Assert.Equal(ResultadoHorario.Ok, _horarios.Guardar(new HorarioDoctor
                {
                    Doctor_id = doctor, Dia_semana = DayOfWeek.Monday,
                    Hora_inicio = TimeSpan.FromHours(inicio), Hora_fin = TimeSpan.FromHours(fin)
                }, out _));
            return doctor;
        }

        private int Bloquear(int? doctor, DateTime inicio, DateTime fin, string motivo)
        {
            Assert.Equal(ResultadoBloqueo.Ok, _bloqueos.Guardar(
                new BloqueoDoctor { Doctor_id = doctor, Fecha_hora_inicio = inicio, Fecha_hora_fin = fin, Motivo = motivo }, out var id));
            return id;
        }

        private ResultadoCita Guardar(int doctor, DateTime inicio, int duracion, out int id, out string? motivo, int? paciente = null) =>
            _citas.Guardar(new Cita
            {
                Paciente_id = paciente ?? _datos.CrearPaciente(), Doctor_id = doctor, Fecha_hora = inicio,
                Duracion_minutos = duracion, Motivo = "Control", Estado = "programada"
            }, out id, out motivo);

        private int Crear(int doctor, DateTime inicio, int duracion = 30, int? paciente = null)
        {
            Assert.Equal(ResultadoCita.Ok, Guardar(doctor, inicio, duracion, out var id, out _, paciente));
            return id;
        }

        // ---------- Horario ----------

        [TeoriaIntegracion]
        [InlineData("09:00", 60, ResultadoCita.Ok)]               // dentro
        [InlineData("08:00", 30, ResultadoCita.Ok)]               // empieza justo al abrir
        [InlineData("11:30", 30, ResultadoCita.Ok)]               // termina justo al cerrar
        [InlineData("08:00", 240, ResultadoCita.Ok)]              // ocupa toda la franja
        [InlineData("13:00", 30, ResultadoCita.Ok)]               // segunda franja
        [InlineData("07:00", 30, ResultadoCita.FueraDeHorario)]   // fuera
        [InlineData("18:00", 30, ResultadoCita.FueraDeHorario)]
        [InlineData("12:00", 30, ResultadoCita.FueraDeHorario)]   // empieza justo al cerrar
        [InlineData("11:45", 30, ResultadoCita.FueraDeHorario)]   // empieza dentro y termina fuera
        [InlineData("07:45", 30, ResultadoCita.FueraDeHorario)]   // empieza fuera y termina dentro
        [InlineData("11:30", 120, ResultadoCita.FueraDeHorario)]  // cruza el almuerzo
        [InlineData("23:45", 30, ResultadoCita.FueraDeHorario)]   // pasa la medianoche
        public void Guardar_SegunElHorario(string hora, int duracion, ResultadoCita esperado)
        {
            int doctor = DoctorConHorario();

            Assert.Equal(esperado, Guardar(doctor, A(Lunes, hora), duracion, out _, out var motivo));
            Assert.Null(motivo);
            Assert.Equal(esperado != ResultadoCita.Ok, !_citas.VerificarDisponibilidadDoctor(doctor, A(Lunes.AddDays(7), hora), null, duracion));
        }

        [HechoIntegracion]
        public void Guardar_DiaSinFranjas_SeRechaza_SiElDoctorTieneHorario() =>
            Assert.Equal(ResultadoCita.FueraDeHorario, Guardar(DoctorConHorario(), A(Lunes.AddDays(1), "09:00"), 30, out _, out _));

        [TeoriaIntegracion]
        [InlineData("03:00")]
        [InlineData("23:45")]
        public void Guardar_DoctorSinFranjas_AtiendeACualquierHora(string hora) =>
            Crear(_datos.CrearDoctor(), A(Lunes, hora));

        [HechoIntegracion]
        public void Guardar_CadaDiaDeLaSemana_UsaSuPropiaFranja()
        {
            foreach (var dia in Enum.GetValues<DayOfWeek>())
            {
                int doctor = _datos.CrearDoctor();
                Assert.Equal(ResultadoHorario.Ok, _horarios.Guardar(new HorarioDoctor
                {
                    Doctor_id = doctor, Dia_semana = dia, Hora_inicio = TimeSpan.FromHours(8), Hora_fin = TimeSpan.FromHours(12)
                }, out _));

                for (var i = 0; i < 7; i++)
                {
                    var fecha = Lunes.AddDays(i);
                    Assert.Equal(fecha.DayOfWeek == dia ? ResultadoCita.Ok : ResultadoCita.FueraDeHorario,
                        Guardar(doctor, A(fecha, "09:00"), 30, out _, out _));
                }
            }
        }

        // ---------- Bloqueos ----------

        [TeoriaIntegracion]
        [InlineData("10:00", 30, false)]  // dentro del bloqueo
        [InlineData("09:45", 30, false)]  // termina dentro
        [InlineData("10:45", 30, false)]  // empieza dentro
        [InlineData("09:30", 120, false)] // lo contiene
        [InlineData("09:30", 30, true)]   // termina justo cuando empieza
        [InlineData("11:00", 30, true)]   // empieza justo cuando termina
        public void Guardar_BloqueoDelDoctor(string hora, int duracion, bool permitido)
        {
            int doctor = DoctorConHorario();
            Bloquear(doctor, A(Lunes, "10:00"), A(Lunes, "11:00"), "Capacitación");

            var resultado = Guardar(doctor, A(Lunes, hora), duracion, out _, out var motivo);

            Assert.Equal(permitido ? ResultadoCita.Ok : ResultadoCita.BloqueoDelDoctor, resultado);
            Assert.Equal(permitido ? null : "Capacitación", motivo);
            Crear(_datos.CrearDoctor(), A(Lunes, hora), duracion); // no afecta a otros doctores
        }

        [HechoIntegracion]
        public void Guardar_Feriado_AfectaATodosLosDoctores()
        {
            var feriado = Lunes.AddDays(70);
            int conHorario = DoctorConHorario(), sinHorario = _datos.CrearDoctor();
            Bloquear(conHorario, feriado, feriado.AddDays(1), "Cita médica");
            Bloquear(null, feriado, feriado.AddDays(1), "Feriado");

            foreach (var doctor in new[] { conHorario, sinHorario })
            {
                Assert.Equal(ResultadoCita.BloqueoDeLaClinica, Guardar(doctor, A(feriado, "09:00"), 30, out _, out var motivo));
                Assert.Equal("Feriado", motivo);
            }
            Crear(sinHorario, feriado.AddDays(1));
        }

        // ---------- Editar y reactivar ----------

        [HechoIntegracion]
        public void Editar_HaciaUnaHoraBloqueadaOFueraDeHorario_SeRechaza()
        {
            var feriado = Lunes.AddDays(77);
            int doctor = DoctorConHorario();
            var id = Crear(doctor, A(Lunes, "09:00"));
            Bloquear(doctor, A(Lunes, "10:00"), A(Lunes, "11:00"), "Capacitación");
            Bloquear(null, feriado, feriado.AddDays(1), "Feriado");

            ResultadoCita Mover(DateTime fecha, int duracion, out string? motivo)
            {
                var cita = _citas.GetById(id)!;
                (cita.Fecha_hora, cita.Duracion_minutos) = (fecha, duracion);
                return _citas.Actualizar(cita, out motivo);
            }

            Assert.Equal(ResultadoCita.BloqueoDelDoctor, Mover(A(Lunes, "10:30"), 30, out var motivo));
            Assert.Equal("Capacitación", motivo);
            Assert.Equal(ResultadoCita.BloqueoDelDoctor, Mover(A(Lunes, "09:00"), 90, out _)); // solo se alarga
            Assert.Equal(ResultadoCita.BloqueoDeLaClinica, Mover(A(feriado, "09:00"), 30, out motivo));
            Assert.Equal("Feriado", motivo);
            Assert.Equal(ResultadoCita.FueraDeHorario, Mover(A(Lunes, "12:15"), 30, out _));
            Assert.Equal(A(Lunes, "09:00"), _citas.GetById(id)!.Fecha_hora);
            Assert.Equal(ResultadoCita.Ok, Mover(A(Lunes, "11:00"), 60, out _));
        }

        [HechoIntegracion]
        public void CitaQueQuedoBloqueada_SePuedeEditarSinMoverla_PeroNoReactivar()
        {
            int doctor = _datos.CrearDoctor();
            var id = Crear(doctor, A(Lunes, "09:00"));
            Bloquear(doctor, Lunes, Lunes.AddDays(1), "Vacaciones");

            var cita = _citas.GetById(id)!;
            cita.Motivo = "Control y limpieza";
            Assert.Equal(ResultadoCita.Ok, _citas.Actualizar(cita));

            Assert.Equal(ResultadoCita.Ok, _citas.CambiarEstadoCita(id, "cancelada"));
            Assert.Equal(ResultadoCita.BloqueoDelDoctor, _citas.CambiarEstadoCita(id, "programada", out var motivo));
            Assert.Equal("Vacaciones", motivo);
        }

        // ---------- Citas afectadas ----------

        [HechoIntegracion]
        public void CitasAfectadas_SoloLasActivasDentroDelBloqueo_YNoSeCancelan()
        {
            int doctor = _datos.CrearDoctor(), otro = _datos.CrearDoctor();
            var dia = Lunes.AddDays(84);
            var tarde = Crear(doctor, A(dia, "15:00"));
            var cruzada = Crear(doctor, A(dia, "07:45"));       // termina dentro del bloqueo
            Crear(doctor, A(dia, "07:15"));                     // termina justo cuando empieza
            Crear(doctor, A(dia, "17:00"));                     // empieza justo cuando termina
            var cancelada = Crear(doctor, A(dia, "10:00"));
            _citas.CambiarEstadoCita(cancelada, "cancelada");
            var deOtro = Crear(otro, A(dia, "11:00"));

            var propio = Bloquear(doctor, A(dia, "08:00"), A(dia, "17:00"), "Vacaciones");
            var clinica = Bloquear(null, A(dia, "08:00"), A(dia, "17:00"), "Feriado");

            Assert.Equal(new[] { cruzada, tarde }, _bloqueos.ListarCitasAfectadas(propio).Select(c => c.Cita_id));
            Assert.Equal(new[] { cruzada, deOtro, tarde }, _bloqueos.ListarCitasAfectadas(clinica).Select(c => c.Cita_id));
            Assert.Equal("programada", _citas.GetById(tarde)!.Estado);
        }

        [HechoIntegracion]
        public void Migracion011_SePuedeEjecutarDosVeces()
        {
            _bd.AplicarScript(BaseDatosTemporalFixture.RutasMigraciones().Single(r => Path.GetFileName(r).StartsWith("011_")));

            Assert.Equal(ResultadoCita.FueraDeHorario, Guardar(DoctorConHorario(), A(Lunes, "07:00"), 30, out _, out _));
        }

        // ---------- Pantallas ----------

        private async Task<(string? Destino, string Html)> EnviarAsync(string ruta, string rol, int idUsuario, Dictionary<string, string>? formulario = null)
        {
            using var peticion = new HttpRequestMessage(formulario is null ? HttpMethod.Get : HttpMethod.Post, ruta);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, idUsuario.ToString());
            if (formulario is not null)
            {
                var (_, inicio) = await EnviarAsync("/", rol, idUsuario);
                var token = Regex.Match(inicio, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
                peticion.Content = new FormUrlEncodedContent(new Dictionary<string, string>(formulario) { ["__RequestVerificationToken"] = token });
            }
            using var r = await _cliente!.SendAsync(peticion);
            return (r.Headers.Location?.OriginalString, WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
        }

        private static Dictionary<string, string> FormularioCita(int paciente, int doctor, DateTime fecha, int id = 0) => new()
        {
            ["Cita_id"] = id.ToString(), ["Paciente_id"] = paciente.ToString(), ["Doctor_id"] = doctor.ToString(),
            ["Fecha_hora"] = fecha.ToString("yyyy-MM-ddTHH:mm"), ["Duracion_minutos"] = "30",
            ["Motivo"] = "Control", ["Estado"] = "programada"
        };

        [HechoIntegracion]
        public async Task Mensajes_ElPacienteNoVeElMotivoPersonal_PeroSiElFeriado()
        {
            var feriado = Lunes.AddDays(91);
            int doctor = DoctorConHorario(), paciente = _datos.CrearPaciente();
            Bloquear(doctor, A(Lunes, "10:00"), A(Lunes, "11:00"), "Operación de rodilla");
            Bloquear(null, feriado, feriado.AddDays(1), "Feriado");
            var id = Crear(doctor, A(Lunes, "15:00"), paciente: paciente);

            foreach (var (ruta, idCita) in new[] { ("/CitaADO/Create", 0), ($"/CitaADO/Edit/{id}", id) })
            {
                async Task<string> Html(string rol, int usuario, DateTime fecha) =>
                    (await EnviarAsync(ruta, rol, usuario, FormularioCita(paciente, doctor, fecha, idCita))).Html;

                var bloqueada = A(Lunes, "10:00");
                var comoPaciente = await Html(Roles.Paciente, paciente, bloqueada);
                Assert.Contains("El doctor no está disponible en ese horario.", comoPaciente);
                Assert.DoesNotContain("rodilla", comoPaciente);
                Assert.Contains("Ese horario está bloqueado: Operación de rodilla", await Html(Roles.Doctor, doctor, bloqueada));

                foreach (var (rol, usuario) in new[] { (Roles.Paciente, paciente), (Roles.Doctor, doctor) })
                {
                    Assert.Contains("Ese horario está bloqueado: Feriado", await Html(rol, usuario, A(feriado, "09:00")));
                    Assert.Contains(MensajeFueraDeHorario, await Html(rol, usuario, A(Lunes, "12:30")));
                }
            }
        }

        [HechoIntegracion]
        public async Task CitasAntiguo_MuestraLosMismosMensajes()
        {
            int doctor = DoctorConHorario(), paciente = _datos.CrearPaciente();
            var id = Crear(doctor, A(Lunes, "15:00"), paciente: paciente);

            foreach (var (ruta, idCita) in new[] { ("/Citas/Create", 0), ($"/Citas/Edit/{id}", id) })
                Assert.Contains(MensajeFueraDeHorario,
                    (await EnviarAsync(ruta, Roles.Doctor, doctor, FormularioCita(paciente, doctor, A(Lunes, "12:30"), idCita))).Html);
        }

        [HechoIntegracion]
        public async Task GuardarBloqueo_AvisaLasCitasAfectadas()
        {
            int doctor = _datos.CrearDoctor();
            var dia = Lunes.AddDays(98);
            Crear(doctor, A(dia, "09:00"));
            Dictionary<string, string> Bloqueo(DateTime fecha) => new()
            {
                ["Inicio"] = fecha.ToString("yyyy-MM-ddTHH:mm"), ["Fin"] = fecha.AddDays(1).ToString("yyyy-MM-ddTHH:mm"), ["Motivo"] = "Vacaciones"
            };

            var (destino, _) = await EnviarAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Doctor, doctor, Bloqueo(dia));
            var (_, html) = await EnviarAsync(destino!, Roles.Doctor, doctor);
            Assert.Contains("Bloqueo agregado correctamente.", html);
            Assert.Contains("Hay 1 cita agendada en ese período.", html);
            Assert.Contains($"{DatosPrueba.NombrePaciente}: {dia:dd}/{dia:MM}/{dia:yyyy} 09:00", html);

            // Sin citas dentro no hay aviso
            (destino, _) = await EnviarAsync($"/DoctorADO/Bloqueos/{doctor}", Roles.Doctor, doctor, Bloqueo(dia.AddDays(2)));
            Assert.DoesNotContain("id=\"citas-afectadas\"", (await EnviarAsync(destino!, Roles.Doctor, doctor)).Html);
        }

        [HechoIntegracion]
        public async Task AvisoDeUnFeriado_MuestraElDoctor_YSoloLoVeElAdministrador()
        {
            int doctor = _datos.CrearDoctor(), otro = _datos.CrearDoctor("Dra. Ana Mora");
            var dia = Lunes.AddDays(105);
            Crear(otro, A(dia, "09:00"));
            var feriado = Bloquear(null, dia, dia.AddDays(1), "Feriado");
            var ruta = $"/DoctorADO/Bloqueos/{doctor}?nuevo={feriado}";

            Assert.Contains("(con Dra. Ana Mora)", (await EnviarAsync(ruta, Roles.Administrador, IdAdministrador)).Html);
            Assert.DoesNotContain("id=\"citas-afectadas\"", (await EnviarAsync(ruta, Roles.Doctor, doctor)).Html);
        }
    }
}
