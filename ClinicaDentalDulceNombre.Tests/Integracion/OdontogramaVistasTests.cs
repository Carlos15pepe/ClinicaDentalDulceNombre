using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // La app real en memoria, conectada a la base temporal de LocalDB
    public sealed class FabricaAppBaseTemporal : FabricaAppPruebas
    {
        private readonly string _cadena;

        public FabricaAppBaseTemporal(string cadena) => _cadena = cadena;

        protected override string CadenaConexion => _cadena;
    }

    // Pantallas de solo lectura del odontograma con datos reales: permisos por dueño y dibujo SVG
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class OdontogramaVistasTests : IDisposable
    {
        private readonly DatosPrueba _datos;
        private readonly OdontogramaADORepository _repo;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public OdontogramaVistasTests(BaseDatosTemporalFixture bd)
        {
            _datos = new DatosPrueba(bd);
            _repo = new OdontogramaADORepository(_datos.Configuracion(), NullLogger<OdontogramaADORepository>.Instance);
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

        // Razor codifica los acentos de las expresiones (ej. &#xED;): GetAsync decodifica el HTML para
        // comparar texto legible; GetCrudoAsync lo deja tal cual (para revisar el escapado)
        private async Task<(HttpStatusCode Codigo, string? Destino, string Html)> GetAsync(string ruta, string rol, int idUsuario)
        {
            var (codigo, destino, crudo) = await GetCrudoAsync(ruta, rol, idUsuario);
            return (codigo, destino, WebUtility.HtmlDecode(crudo));
        }

        private async Task<(HttpStatusCode Codigo, string? Destino, string Html)> GetCrudoAsync(string ruta, string rol, int idUsuario)
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, idUsuario.ToString());
            using var respuesta = await _cliente!.SendAsync(peticion);
            var location = respuesta.Headers.Location;
            var destino = location is null ? null : location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0];
            return (respuesta.StatusCode, destino, await respuesta.Content.ReadAsStringAsync());
        }

        // Paciente con un odontograma mixto de ejemplo; devuelve (idPaciente, idOdontograma)
        private (int IdPaciente, int IdOdontograma) CrearPacienteConOdontograma(string denticion = "M", string? observaciones = "Usar hilo dental")
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2, 10, 0, 0));
            var marcas = denticion == "M"
                ? DatosPrueba.Marcas("16:O:CARIES:P;16:M:OBTURACION:T;21::CORONA:T;48::AUSENTE:T;55:V:SELLANTE:T;36::EXTRACCION_INDICADA:P")
                : DatosPrueba.Marcas("16:O:CARIES:P");
            var r = _repo.Guardar(idDiagnostico, denticion, observaciones, marcas, "Prueba de vistas");
            return (idPaciente, r.IdOdontograma!.Value);
        }

        private static int Contar(string html, string patron) => Regex.Matches(html, patron).Count;

        // ---------- Ver ----------

        [HechoIntegracion]
        public async Task Ver_PacienteDueno_VeElDibujoLasMarcasYLasObservaciones()
        {
            var (idPaciente, idOdontograma) = CrearPacienteConOdontograma();

            var (codigo, _, html) = await GetAsync($"/OdontogramaADO/Ver/{idOdontograma}", Roles.Paciente, idPaciente);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Equal(52, Contar(html, "<g class=\"odo-diente[^\"]*\" data-diente=\""));   // dentición mixta
            Assert.Equal(52 * 5, Contar(html, "<polygon class=\"odo-cara"));
            // 16 es superior derecho del paciente (cuadrante 1): oclusal en rojo con su letra y título
            Assert.Matches("<polygon class=\"odo-cara por-tratar\" data-cara=\"O\" data-posicion=\"centro\"[^>]*>\\s*<title>16 · Oclusal: Caries \\(por tratar\\)</title>", html);
            Assert.Matches("<polygon class=\"odo-cara tratado\" data-cara=\"M\" data-posicion=\"derecha\"", html);
            Assert.Matches("<polygon class=\"odo-cara tratado\" data-cara=\"V\" data-posicion=\"arriba\"[^>]*>\\s*<title>55 · Vestibular: Sellante", html);
            Assert.Contains("<circle class=\"odo-simbolo tratado\" data-estado=\"CORONA\"", html);
            Assert.Contains("class=\"odo-diente ausente con-hallazgos\" data-diente=\"48\"", html);
            Assert.Contains("data-estado=\"EXTRACCION_INDICADA\"", html);
            Assert.Contains("<title>Diente 21: Corona (tratado/existente)</title>", html);
            Assert.Contains("Usar hilo dental", html);                 // observaciones visibles para el paciente
            Assert.Contains("Extracción indicada", html);              // tabla de hallazgos y leyenda
            Assert.Contains("href=\"/OdontogramaADO/MisOdontogramas\"", html);
            Assert.DoesNotContain("editable hasta", html);             // el plazo de edición solo lo ve el personal
            Assert.Contains("/css/odontograma.css", html);
        }

        [HechoIntegracion]
        public async Task Ver_OtroPaciente_RecibeAccesoDenegado()
        {
            var (_, idOdontograma) = CrearPacienteConOdontograma();
            var otroPaciente = _datos.CrearPaciente();

            var (codigo, destino, _) = await GetAsync($"/OdontogramaADO/Ver/{idOdontograma}", Roles.Paciente, otroPaciente);

            Assert.Equal(HttpStatusCode.Redirect, codigo);
            Assert.Equal("/Home/AccessDenied", destino);
        }

        [HechoIntegracion]
        public async Task Ver_Doctor_VeCualquieraYElPlazoDeEdicion()
        {
            var (idPaciente, idOdontograma) = CrearPacienteConOdontograma();

            // Aunque el id del doctor coincida con el del paciente, lo que cuenta es el rol
            var (codigo, _, html) = await GetAsync($"/OdontogramaADO/Ver/{idOdontograma}", Roles.Doctor, 999999);
            var (codigoMismoId, _, _) = await GetAsync($"/OdontogramaADO/Ver/{idOdontograma}", Roles.Doctor, idPaciente);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Equal(HttpStatusCode.OK, codigoMismoId);
            Assert.Contains("editable hasta el", html);
            Assert.Contains($"href=\"/OdontogramaADO/Historial/{idPaciente}\"", html);
        }

        [HechoIntegracion]
        public async Task Ver_FueraDelPlazo_ElDoctorLoVeComoSoloLectura()
        {
            var (_, idOdontograma) = CrearPacienteConOdontograma();
            _datos.EnvejecerOdontograma(idOdontograma, 25 * 60);

            var (_, _, html) = await GetAsync($"/OdontogramaADO/Ver/{idOdontograma}", Roles.Doctor, 1);

            Assert.Contains("solo lectura (pasaron más de 24 horas)", html);
        }

        [TeoriaIntegracion]
        [InlineData("P", 32)]
        [InlineData("T", 20)]
        public async Task Ver_DibujaSoloLosDientesDeLaDenticion(string denticion, int dientes)
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2));
            var marca = denticion == "P" ? "16:O:CARIES:P" : "55:O:CARIES:P";
            var r = _repo.Guardar(idDiagnostico, denticion, null, DatosPrueba.Marcas(marca), "Prueba");

            var (_, _, html) = await GetAsync($"/OdontogramaADO/Ver/{r.IdOdontograma}", Roles.Doctor, 1);

            Assert.Equal(dientes, Contar(html, "data-diente=\""));
            Assert.DoesNotContain("odo-plano-oclusal\" x1=\"0\" y1=\"0\"", html);
        }

        [TeoriaIntegracion]
        [InlineData("Dr. Katherine Solano Rodriguez", "Dr. Katherine Solano Rodriguez")]
        [InlineData("Dra. Ana Mora", "Dra. Ana Mora")]
        [InlineData("Luis Vargas", "Dr(a). Luis Vargas")]
        public async Task VerEHistorial_NoDuplicanElTituloDelDoctor(string nombreDoctor, string mostrado)
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2), nombreDoctor);
            var r = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");

            var (_, _, ver) = await GetAsync($"/OdontogramaADO/Ver/{r.IdOdontograma}", Roles.Paciente, idPaciente);
            var (_, _, historial) = await GetAsync($"/OdontogramaADO/Historial/{idPaciente}", Roles.Doctor, 1);

            foreach (var html in new[] { ver, historial })
            {
                Assert.Contains(mostrado, html);
                Assert.DoesNotContain("Dr(a). Dr", html);
            }
        }

        [HechoIntegracion]
        public async Task Ver_Inexistente_Devuelve404()
        {
            var (codigo, _, _) = await GetAsync($"/OdontogramaADO/Ver/{int.MaxValue}", Roles.Doctor, 1);

            Assert.Equal(HttpStatusCode.NotFound, codigo);
        }

        [HechoIntegracion]
        public async Task Ver_EscapaElTextoDeNotasYObservaciones()
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2));
            var marcas = DatosPrueba.Marcas("16:O:CARIES:P");
            marcas[0].Nota = "<script>alert(1)</script>";
            var r = _repo.Guardar(idDiagnostico, "P", "<b>negrita</b>", marcas, "Prueba");

            var (_, _, html) = await GetCrudoAsync($"/OdontogramaADO/Ver/{r.IdOdontograma}", Roles.Paciente, idPaciente);

            Assert.DoesNotContain("<script>alert(1)</script>", html);
            Assert.DoesNotContain("<b>negrita</b>", html);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        }

        // ---------- MisOdontogramas ----------

        [HechoIntegracion]
        public async Task MisOdontogramas_SoloListaLosDelPacienteDeLaSesion()
        {
            var (idPaciente, idPropio) = CrearPacienteConOdontograma();
            var (_, idAjeno) = CrearPacienteConOdontograma();

            var (codigo, _, html) = await GetAsync("/OdontogramaADO/MisOdontogramas", Roles.Paciente, idPaciente);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Contains($"href=\"/OdontogramaADO/Ver/{idPropio}\"", html);
            Assert.DoesNotContain($"href=\"/OdontogramaADO/Ver/{idAjeno}\"", html);
            Assert.Contains("Último odontograma", html);
            Assert.Equal(52, Contar(html, "data-diente=\""));
        }

        [HechoIntegracion]
        public async Task MisOdontogramas_SinOdontogramas_MuestraAviso()
        {
            var (codigo, _, html) = await GetAsync("/OdontogramaADO/MisOdontogramas", Roles.Paciente, _datos.CrearPaciente());

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Contains("Todavía no tiene odontogramas registrados.", html);
        }

        // ---------- Historial ----------

        [HechoIntegracion]
        public async Task Historial_Doctor_VeElUltimoYLaListaDelPaciente()
        {
            var idPaciente = _datos.CrearPaciente();
            var antiguo = _repo.Guardar(_datos.CrearDiagnostico(idPaciente, new DateTime(2026, 2, 1)), "P", null,
                DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");
            var reciente = _repo.Guardar(_datos.CrearDiagnostico(idPaciente, new DateTime(2026, 8, 1)), "P", null,
                DatosPrueba.Marcas("16:O:OBTURACION:T;17:O:CARIES:P"), "Prueba");

            var (codigo, _, html) = await GetAsync($"/OdontogramaADO/Historial/{idPaciente}", Roles.Doctor, 1);

            Assert.Equal(HttpStatusCode.OK, codigo);
            Assert.Contains(DatosPrueba.NombrePaciente, html);
            Assert.Contains("cita del 01/08/2026", html); // el último es el de la cita más reciente
            var posReciente = html.IndexOf($"href=\"/OdontogramaADO/Ver/{reciente.IdOdontograma}\"", StringComparison.Ordinal);
            var posAntiguo = html.IndexOf($"href=\"/OdontogramaADO/Ver/{antiguo.IdOdontograma}\"", StringComparison.Ordinal);
            Assert.True(posReciente >= 0 && posAntiguo > posReciente);
        }

        [HechoIntegracion]
        public async Task Historial_PacienteSinOdontogramas_MuestraAviso()
        {
            var (_, _, html) = await GetAsync($"/OdontogramaADO/Historial/{_datos.CrearPaciente()}", Roles.Doctor, 1);

            Assert.Contains("Este paciente todavía no tiene odontogramas registrados.", html);
        }

        [HechoIntegracion]
        public async Task Historial_PacienteInexistente_Devuelve404()
        {
            var (codigo, _, _) = await GetAsync($"/OdontogramaADO/Historial/{int.MaxValue}", Roles.Doctor, 1);

            Assert.Equal(HttpStatusCode.NotFound, codigo);
        }
    }
}
