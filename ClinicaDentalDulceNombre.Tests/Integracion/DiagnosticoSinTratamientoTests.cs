using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migración 005: el tratamiento del diagnóstico es opcional (Diagnosticos.id_tratamiento admite NULL).
    // Crear y editar sin tratamiento por el repositorio y por los formularios, y "Sin tratamiento" en
    // las vistas y el reporte PDF.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class DiagnosticoSinTratamientoTests : IDisposable
    {
        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly DiagnosticoADORepository _repo;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public DiagnosticoSinTratamientoTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
            _datos = new DatosPrueba(bd);
            _repo = new DiagnosticoADORepository(_datos.Configuracion(), NullLogger<DiagnosticoADORepository>.Instance);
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

        // ---------- auxiliares ----------

        private record Respuesta(HttpStatusCode Codigo, string? Destino, string Html, string? TipoContenido);

        private async Task<Respuesta> EnviarAsync(HttpMethod metodo, string ruta, HttpContent? contenido = null)
        {
            using var peticion = new HttpRequestMessage(metodo, ruta) { Content = contenido };
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, Roles.Doctor);
            using var r = await _cliente!.SendAsync(peticion);
            var location = r.Headers.Location;
            var destino = location is null ? null : location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0];
            var tipo = r.Content.Headers.ContentType?.MediaType;
            var html = tipo == "application/pdf" ? string.Empty : WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
            return new Respuesta(r.StatusCode, destino, html, tipo);
        }

        private Task<Respuesta> GetAsync(string ruta) => EnviarAsync(HttpMethod.Get, ruta);

        private static string Token(Respuesta pagina)
        {
            var token = Regex.Match(pagina.Html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            Assert.False(string.IsNullOrEmpty(token), $"No se encontró el token antiforgery ({pagina.Codigo} {pagina.Destino})");
            return token;
        }

        private static MultipartFormDataContent Formulario(string token, params (string Nombre, string Valor)[] campos)
        {
            var form = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
            foreach (var (nombre, valor) in campos)
                form.Add(new StringContent(valor), nombre);
            return form;
        }

        private int? IdTratamientoEnBase(int idDiagnostico) => _datos.Escalar(
            "SELECT ISNULL(id_tratamiento, -1) FROM dbo.Diagnosticos WHERE id_diagnostico = @d", ("@d", idDiagnostico)) is var v && v == -1 ? null : v;

        private int CrearDiagnosticoSinTratamiento()
        {
            var idPaciente = _datos.CrearPaciente();
            var idCita = _datos.CrearCita(idPaciente, new DateTime(2026, 12, 4, 9, 0, 0));
            return _datos.Escalar(
                "INSERT INTO dbo.Diagnosticos (id_cita, id_paciente, id_doctor, id_tratamiento, fecha_diagnostico) " +
                "OUTPUT inserted.id_diagnostico SELECT id_cita, id_paciente, id_doctor, NULL, dbo.fn_ahora_costa_rica() FROM dbo.Citas WHERE id_cita = @c",
                ("@c", idCita));
        }

        // ---------- migración 005 ----------

        [HechoIntegracion]
        public void Migracion005_LaColumnaAdmiteNullYConservaLaLlaveForanea()
        {
            Assert.Equal(1, _datos.Escalar(
                "SELECT CAST(is_nullable AS INT) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Diagnosticos') AND name = 'id_tratamiento'"));
            Assert.Equal(1, _datos.Escalar(
                "SELECT COUNT(*) FROM sys.foreign_key_columns fk JOIN sys.columns c ON c.object_id = fk.parent_object_id AND c.column_id = fk.parent_column_id " +
                "WHERE fk.parent_object_id = OBJECT_ID('dbo.Diagnosticos') AND c.name = 'id_tratamiento' AND fk.referenced_object_id = OBJECT_ID('dbo.Tratamientos')"));

            // Con valor, el tratamiento debe existir
            var idCita = _datos.CrearCita(_datos.CrearPaciente(), new DateTime(2026, 12, 4, 10, 0, 0));
            var error = Assert.Throws<SqlException>(() => _datos.Escalar(
                "INSERT INTO dbo.Diagnosticos (id_cita, id_paciente, id_doctor, id_tratamiento, fecha_diagnostico) " +
                "OUTPUT inserted.id_diagnostico SELECT id_cita, id_paciente, id_doctor, 2147483647, dbo.fn_ahora_costa_rica() FROM dbo.Citas WHERE id_cita = @c",
                ("@c", idCita)));
            Assert.Equal(547, error.Number); // conflicto con la FOREIGN KEY
        }

        [HechoIntegracion]
        public void Migracion005_SePuedeEjecutarDeNuevo()
        {
            var ruta = BaseDatosTemporalFixture.RutasMigraciones().Single(r => Path.GetFileName(r).StartsWith("005_"));

            _bd.AplicarScript(ruta);

            Assert.Equal(1, _datos.Escalar(
                "SELECT CAST(is_nullable AS INT) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Diagnosticos') AND name = 'id_tratamiento'"));
        }

        // ---------- repositorio ----------

        [HechoIntegracion]
        public void Repositorio_CreaYLeeUnDiagnosticoSinTratamiento()
        {
            var idPaciente = _datos.CrearPaciente();
            var idCita = _datos.CrearCita(idPaciente, new DateTime(2026, 12, 4, 11, 0, 0));
            var idDoctor = _datos.Escalar("SELECT id_doctor FROM dbo.Citas WHERE id_cita = @c", ("@c", idCita));

            var id = _repo.Insert(new Diagnostico { IdCita = idCita, IdPaciente = idPaciente, IdDoctor = idDoctor, Comentario = "Control" });

            Assert.True(id > 1);
            Assert.Null(IdTratamientoEnBase(id));
            var leido = _repo.GetById(id)!;
            Assert.Null(leido.IdTratamiento);
            Assert.False(leido.TieneTratamiento);
            Assert.Equal("Sin tratamiento", leido.TratamientoParaMostrar);
            // Las demás consultas (LEFT JOIN) también lo devuelven
            Assert.Contains(_repo.GetAll(), d => d.IdDiagnostico == id);
            Assert.Contains(_repo.GetDiagnosticosPorPaciente(idPaciente), d => d.IdDiagnostico == id);
            Assert.Contains(_repo.GetDiagnosticosPorRangoFechas(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1)), d => d.IdDiagnostico == id);
            Assert.Equal(id, _repo.GetByCitaId(idCita)!.IdDiagnostico);
        }

        [HechoIntegracion]
        public void Repositorio_QuitaYVuelveAPonerElTratamiento()
        {
            var id = _datos.CrearDiagnostico(); // con tratamiento
            var diagnostico = _repo.GetById(id)!;
            var idTratamiento = diagnostico.IdTratamiento;
            Assert.NotNull(idTratamiento);

            diagnostico.IdTratamiento = null;
            Assert.True(_repo.Update(diagnostico));
            Assert.Null(IdTratamientoEnBase(id));

            diagnostico.IdTratamiento = idTratamiento;
            Assert.True(_repo.Update(diagnostico));
            Assert.Equal(idTratamiento, IdTratamientoEnBase(id));
        }

        // ---------- formularios ----------

        [HechoIntegracion]
        public async Task FormularioCrear_SinTratamiento_GuardaNullYAbreElEditor()
        {
            var idCita = _datos.CrearCita(_datos.CrearPaciente(), new DateTime(2026, 12, 4, 12, 0, 0));
            var token = Token(await GetAsync("/DiagnosticoADO/Create"));

            var r = await EnviarAsync(HttpMethod.Post, "/DiagnosticoADO/Create", Formulario(token,
                ("IdCita", idCita.ToString()), ("IdPaciente", "0"), ("IdDoctor", "0"),
                ("IdTratamiento", ""), ("Comentario", "Revisión general")));

            var id = _datos.Escalar("SELECT id_diagnostico FROM dbo.Diagnosticos WHERE id_cita = @c", ("@c", idCita));
            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal($"/OdontogramaADO/Editar/{id}", r.Destino);
            Assert.Null(IdTratamientoEnBase(id));
        }

        [HechoIntegracion]
        public async Task FormularioEditar_QuitaElTratamiento()
        {
            var id = _datos.CrearDiagnostico(); // con tratamiento
            var actual = _repo.GetById(id)!;
            var pagina = await GetAsync($"/DiagnosticoADO/Edit/{id}");

            var r = await EnviarAsync(HttpMethod.Post, $"/DiagnosticoADO/Edit/{id}", Formulario(Token(pagina),
                ("IdDiagnostico", id.ToString()), ("IdCita", actual.IdCita.ToString()),
                ("IdPaciente", actual.IdPaciente.ToString()), ("IdDoctor", actual.IdDoctor.ToString()),
                ("IdTratamiento", ""), ("Comentario", "Sin tratamiento por ahora")));

            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal("/DiagnosticoADO", r.Destino);
            Assert.Null(IdTratamientoEnBase(id));
            Assert.Equal("Sin tratamiento por ahora", _repo.GetById(id)!.Comentario);
        }

        [HechoIntegracion]
        public async Task FormularioEditar_AsignaTratamientoAUnDiagnosticoQueNoTenia()
        {
            var id = CrearDiagnosticoSinTratamiento();
            var actual = _repo.GetById(id)!;
            var idTratamiento = _datos.CrearTratamiento();
            var pagina = await GetAsync($"/DiagnosticoADO/Edit/{id}");

            var r = await EnviarAsync(HttpMethod.Post, $"/DiagnosticoADO/Edit/{id}", Formulario(Token(pagina),
                ("IdDiagnostico", id.ToString()), ("IdCita", actual.IdCita.ToString()),
                ("IdPaciente", actual.IdPaciente.ToString()), ("IdDoctor", actual.IdDoctor.ToString()),
                ("IdTratamiento", idTratamiento.ToString())));

            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal(idTratamiento, IdTratamientoEnBase(id));
        }

        // ---------- vistas y reporte ----------

        [HechoIntegracion]
        public async Task Vistas_MuestranSinTratamiento()
        {
            var id = CrearDiagnosticoSinTratamiento();
            var idPaciente = _repo.GetById(id)!.IdPaciente;

            var detalle = await GetAsync($"/DiagnosticoADO/Details/{id}");
            var listado = await GetAsync("/DiagnosticoADO");
            var ficha = await GetAsync($"/PacienteADO/Details/{idPaciente}");
            var editar = await GetAsync($"/DiagnosticoADO/Edit/{id}");

            Assert.Equal(HttpStatusCode.OK, detalle.Codigo);
            Assert.Contains("data-sin-tratamiento", detalle.Html);
            Assert.Contains("Sin tratamiento", detalle.Html);
            Assert.DoesNotContain("ID Tratamiento:", detalle.Html);
            Assert.Contains("<span class=\"badge bg-secondary\">Sin tratamiento</span>", listado.Html);
            Assert.DoesNotContain("No asignado", listado.Html);
            Assert.Contains("<td>Sin tratamiento</td>", ficha.Html);
            Assert.Equal(HttpStatusCode.OK, editar.Codigo);
        }

        // Costo: "—" sin monto (antes "$0.00" en el listado) y colones es-CR con monto
        [HechoIntegracion]
        public async Task Costo_ListadoYDetalle_GuionSinMontoYColonesConMonto()
        {
            var sinCosto = CrearDiagnosticoSinTratamiento();
            var conCosto = _datos.CrearDiagnostico();
            _datos.Escalar("UPDATE dbo.Diagnosticos SET costo = 25000 WHERE id_diagnostico = @d; SELECT @@ROWCOUNT", ("@d", conCosto));
            var colones = MonedaHelper.Formatear(25000m);

            var listado = await GetAsync("/DiagnosticoADO");
            var detalleSin = await GetAsync($"/DiagnosticoADO/Details/{sinCosto}");
            var detalleCon = await GetAsync($"/DiagnosticoADO/Details/{conCosto}");

            Assert.DoesNotContain("$0.00", listado.Html);
            Assert.Contains($"<span class=\"text-muted\">{MonedaHelper.SinMonto}</span>", listado.Html);
            Assert.Contains($"<span class=\"fw-bold text-success\">{colones}</span>", listado.Html);
            Assert.Contains($"<strong>Costo:</strong>", detalleSin.Html);
            Assert.Contains($"<span class=\"text-muted\">{MonedaHelper.SinMonto}</span>", detalleSin.Html);
            Assert.DoesNotContain("No especificado", detalleSin.Html);
            Assert.Contains($"<span class=\"fw-bold text-success\">{colones}</span>", detalleCon.Html);
        }

        [HechoIntegracion]
        public async Task ReporteCompleto_ConDiagnosticoSinTratamiento_GeneraElPdf()
        {
            CrearDiagnosticoSinTratamiento();

            var r = await GetAsync("/DiagnosticoADO/GenerarReporteCompleto");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Equal("application/pdf", r.TipoContenido);
        }

        [Fact]
        public void Modelo_TextoParaMostrar()
        {
            Assert.Equal("Sin tratamiento", new Diagnostico().TratamientoParaMostrar);
            Assert.Equal("Sin tratamiento", new Diagnostico { IdTratamiento = 3, TratamientoNombre = " " }.TratamientoParaMostrar);
            Assert.Equal("Limpieza", new Diagnostico { IdTratamiento = 3, TratamientoNombre = "Limpieza" }.TratamientoParaMostrar);
        }
    }
}
