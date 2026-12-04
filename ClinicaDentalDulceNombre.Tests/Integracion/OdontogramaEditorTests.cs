using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Controllers;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Editar GET/POST con la app real sobre la base temporal: precarga, validación en el servidor,
    // plazo de 24 horas, antiforgery y bitácora con quién guardó.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class OdontogramaEditorTests : IDisposable
    {
        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly OdontogramaADORepository _repo;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public OdontogramaEditorTests(BaseDatosTemporalFixture bd)
        {
            _bd = bd;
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

        // Html: decodificado (acentos legibles); Crudo: tal cual llegó (para leer atributos como MarcasJson)
        private record Respuesta(HttpStatusCode Codigo, string? Destino, string Html, string Crudo);

        private async Task<Respuesta> EnviarAsync(HttpMethod metodo, string ruta, string rol = Roles.Doctor, int idUsuario = 7,
            Dictionary<string, string>? formulario = null)
        {
            using var peticion = new HttpRequestMessage(metodo, ruta);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, idUsuario.ToString());
            if (formulario is not null) peticion.Content = new FormUrlEncodedContent(formulario);
            using var r = await _cliente!.SendAsync(peticion);
            var location = r.Headers.Location;
            var destino = location is null ? null : location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0];
            var crudo = await r.Content.ReadAsStringAsync();
            return new Respuesta(r.StatusCode, destino, WebUtility.HtmlDecode(crudo), crudo);
        }

        private Task<Respuesta> GetAsync(string ruta, string rol = Roles.Doctor, int idUsuario = 7) =>
            EnviarAsync(HttpMethod.Get, ruta, rol, idUsuario);

        // GET del editor para obtener el token antiforgery (y su cookie) y luego POST del formulario
        private async Task<Respuesta> GuardarAsync(int idDiagnostico, string denticion, string marcasJson, string? observaciones = null)
        {
            var pagina = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}");
            var token = Regex.Match(pagina.Html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            Assert.False(string.IsNullOrEmpty(token), $"No se encontró el token antiforgery (GET devolvió {pagina.Codigo} {pagina.Destino})");

            return await EnviarAsync(HttpMethod.Post, $"/OdontogramaADO/Editar/{idDiagnostico}", formulario: new()
            {
                ["__RequestVerificationToken"] = token,
                ["Denticion"] = denticion,
                ["Observaciones"] = observaciones ?? string.Empty,
                ["MarcasJson"] = marcasJson
            });
        }

        private static string Json(string marcas) => OdontogramaHelper.SerializarMarcas(DatosPrueba.Marcas(marcas));

        private static string ValorMarcasJson(Respuesta r) => WebUtility.HtmlDecode(
            Regex.Match(r.Crudo, "<input type=\"hidden\" name=\"MarcasJson\" value=\"([^\"]*)\"").Groups[1].Value);

        // ---------- GET ----------

        [HechoIntegracion]
        public async Task Get_Nuevo_SinAnterior_MuestraElEditorVacioConLosAvisos()
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Registrar odontograma", r.Html);
            Assert.Contains("data-odontograma-editor", r.Html);
            Assert.Equal("[]", ValorMarcasJson(r));
            Assert.Matches("id=\"denticion-P\" value=\"P\" checked=\"checked\"", r.Html); // sin fecha de nacimiento: permanente
            Assert.Contains("Estas observaciones son visibles para el paciente.", r.Html);
            Assert.Contains("Las notas de cada hallazgo son visibles para el paciente.", r.Html);
            Assert.Contains("/js/odontograma.js", r.Html);
            Assert.Contains("data-odontograma-catalogo>{\"estados\":[", r.Html);
            Assert.Equal(52 + 32 + 20, Regex.Matches(r.Html, "data-diente=\"").Count); // una vista por dentición
            Assert.DoesNotContain("data-odontograma-precarga", r.Html);
        }

        [TeoriaIntegracion]
        [InlineData(4, "T")]
        [InlineData(9, "M")]
        [InlineData(30, "P")]
        public async Task Get_Nuevo_SinAnterior_SugiereLaDenticionPorEdad(int edad, string denticion)
        {
            var idPaciente = _datos.CrearPaciente();
            var fechaCita = new DateTime(2026, 11, 20, 9, 0, 0);
            _bd.EjecutarEscalar($"UPDATE dbo.Pacientes SET fecha_nacimiento = '{fechaCita.AddYears(-edad):yyyy-MM-dd}' WHERE id_paciente = {idPaciente}");
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, fechaCita);

            var r = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}");

            Assert.Matches($"id=\"denticion-{denticion}\" value=\"{denticion}\" checked=\"checked\"", r.Html);
        }

        [HechoIntegracion]
        public async Task Get_Nuevo_ConAnterior_PrecargaElUltimoOdontogramaSinObservaciones()
        {
            var idPaciente = _datos.CrearPaciente();
            var anterior = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 5, 10, 8, 0, 0));
            _repo.Guardar(anterior, "M", "Observación de la consulta anterior",
                DatosPrueba.Marcas("16:O:OBTURACION:T;55::CORONA:T;36::AUSENTE:T"), "Prueba");
            var nuevo = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 20, 8, 0, 0));

            var r = await GetAsync($"/OdontogramaADO/Editar/{nuevo}");

            Assert.Contains("Se precargaron 3 hallazgo(s) del odontograma de la cita del 10/05/2026", r.Html);
            Assert.Matches("id=\"denticion-M\" value=\"M\" checked=\"checked\"", r.Html);
            Assert.True(OdontogramaHelper.IntentarLeerMarcas(ValorMarcasJson(r), out var marcas, out _));
            Assert.Equal(3, marcas.Count);
            Assert.DoesNotContain("Observación de la consulta anterior", r.Html);
        }

        [HechoIntegracion]
        public async Task Get_Existente_DentroDelPlazo_CargaSusDatosYElAvisoDelPlazo()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            _repo.Guardar(idDiagnostico, "P", "Control en 6 meses", DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");

            var r = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Editar odontograma", r.Html);
            Assert.Contains("Se puede editar hasta el", r.Html);
            Assert.Contains("Control en 6 meses</textarea>", r.Html);
            Assert.Contains("\"estado\":\"CARIES\"", ValorMarcasJson(r));
        }

        [HechoIntegracion]
        public async Task Get_Existente_FueraDelPlazo_RedirigeAVerConElAviso()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");
            _datos.EnvejecerOdontograma(creado.IdOdontograma!.Value, 24 * 60);

            var r = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}");
            var ver = await GetAsync($"/OdontogramaADO/Ver/{creado.IdOdontograma}");

            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal($"/OdontogramaADO/Ver/{creado.IdOdontograma}", r.Destino);
            Assert.Contains(OdontogramaADOController.MensajePlazoVencido, ver.Html); // TempData en el layout
            Assert.DoesNotContain("Editar odontograma</a>", ver.Html);
        }

        [HechoIntegracion]
        public async Task Get_DiagnosticoInexistente_Devuelve404()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await GetAsync($"/OdontogramaADO/Editar/{int.MaxValue}")).Codigo);
        }

        [HechoIntegracion]
        public async Task Ver_MuestraElBotonEditarSoloAlPersonalYDentroDelPlazo()
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2));
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");
            var enlace = $"href=\"/OdontogramaADO/Editar/{idDiagnostico}\"";

            Assert.Contains(enlace, (await GetAsync($"/OdontogramaADO/Ver/{creado.IdOdontograma}")).Html);
            Assert.DoesNotContain(enlace, (await GetAsync($"/OdontogramaADO/Ver/{creado.IdOdontograma}", Roles.Paciente, idPaciente)).Html);
        }

        // ---------- POST ----------

        [HechoIntegracion]
        public async Task Post_Valido_CreaRedirigeAVerYRegistraQuienGuardo()
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = await GuardarAsync(idDiagnostico, "P", Json("16:O:CARIES:P;21::CORONA:T"), "  Control en 6 meses ");

            var o = _repo.ObtenerPorDiagnostico(idDiagnostico);
            Assert.NotNull(o);
            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal($"/OdontogramaADO/Ver/{o!.IdOdontograma}", r.Destino);
            Assert.Equal("Control en 6 meses", o.Observaciones);
            Assert.Equal(2, o.Marcas.Count);
            Assert.Equal(1, _datos.Escalar(
                "SELECT COUNT(*) FROM dbo.BitacoraMovimientos WHERE nombre_tabla = 'Odontogramas' AND id_registro_afectado = @id " +
                "AND CAST(detalle AS VARCHAR(MAX)) LIKE '%Guardado por: Usuario de Prueba (Doctor, id 7).'", ("@id", o.IdOdontograma)));
            Assert.Contains("Odontograma registrado correctamente.", (await GetAsync(r.Destino!)).Html);
        }

        [HechoIntegracion]
        public async Task Post_DentroDelPlazo_Actualiza()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");

            var r = await GuardarAsync(idDiagnostico, "P", Json("16:O:OBTURACION:T"));

            Assert.Equal($"/OdontogramaADO/Ver/{creado.IdOdontograma}", r.Destino);
            Assert.Equal("OBTURACION", _repo.ObtenerPorId(creado.IdOdontograma!.Value)!.Marcas.Single().CodigoEstado);
        }

        [HechoIntegracion]
        public async Task Post_FueraDelPlazo_NoCambiaNadaYRedirigeAVer()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");
            var pagina = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}"); // aún editable: obtiene el token
            var token = Regex.Match(pagina.Html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            _datos.EnvejecerOdontograma(creado.IdOdontograma!.Value, 24 * 60 + 1); // vence mientras el doctor edita

            var r = await EnviarAsync(HttpMethod.Post, $"/OdontogramaADO/Editar/{idDiagnostico}", formulario: new()
            {
                ["__RequestVerificationToken"] = token,
                ["Denticion"] = "P",
                ["MarcasJson"] = Json("16:O:OBTURACION:T")
            });

            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal($"/OdontogramaADO/Ver/{creado.IdOdontograma}", r.Destino);
            Assert.Equal("CARIES", _repo.ObtenerPorId(creado.IdOdontograma.Value)!.Marcas.Single().CodigoEstado);
        }

        [TeoriaIntegracion]
        [InlineData("P", "16:O:CARIES:T", "Caries siempre se registra como por tratar (diente 16).")]
        [InlineData("P", "55:O:CARIES:P", "El diente 55 es temporal y el odontograma es de dentición permanente.")]
        [InlineData("P", "16::AUSENTE:T;16::IMPLANTE:T", "El diente 16 está marcado como ausente y no puede tener otras marcas.")]
        [InlineData("", "16:O:CARIES:P", "Seleccione la dentición: permanente, temporal o mixta.")]
        public async Task Post_Invalido_MuestraElErrorEnEspanolYNoGuarda(string denticion, string marcas, string mensaje)
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = await GuardarAsync(idDiagnostico, denticion, Json(marcas));

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains(mensaje, r.Html);
            Assert.Contains("data-odontograma-editor", r.Html);
            Assert.Null(_repo.ObtenerPorDiagnostico(idDiagnostico));
        }

        [TeoriaIntegracion]
        [InlineData("{no es json")]
        [InlineData("[{\"diente\":\"16\"}]")]
        [InlineData("[null]")]
        public async Task Post_JsonRoto_MuestraErrorSinFallar(string json)
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = await GuardarAsync(idDiagnostico, "P", json);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Los datos del odontograma no tienen el formato esperado.", r.Html);
            Assert.Equal("[]", ValorMarcasJson(r));
            Assert.Null(_repo.ObtenerPorDiagnostico(idDiagnostico));
        }

        [HechoIntegracion]
        public async Task Post_ObservacionesDemasiadoLargas_SeRechazan()
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = await GuardarAsync(idDiagnostico, "P", "[]", new string('a', OdontogramaHelper.LargoMaximoObservaciones + 1));

            Assert.Contains("Las observaciones no pueden superar los 1000 caracteres.", r.Html);
            Assert.Null(_repo.ObtenerPorDiagnostico(idDiagnostico));
        }

        [HechoIntegracion]
        public async Task Post_SinTokenAntiforgery_Devuelve400()
        {
            var idDiagnostico = _datos.CrearDiagnostico();

            var r = await EnviarAsync(HttpMethod.Post, $"/OdontogramaADO/Editar/{idDiagnostico}", formulario: new()
            {
                ["Denticion"] = "P",
                ["MarcasJson"] = Json("16:O:CARIES:P")
            });

            Assert.Equal(HttpStatusCode.BadRequest, r.Codigo);
            Assert.Null(_repo.ObtenerPorDiagnostico(idDiagnostico));
        }

        [HechoIntegracion]
        public async Task Post_ErrorDeLaBase_MuestraMensajeGenericoSinDetalles()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            _bd.EjecutarEscalar(
                "CREATE TRIGGER dbo.tr_prueba_falla_editor ON dbo.OdontogramaDetalle AFTER INSERT AS " +
                "THROW 50003, N'Detalle interno que no debe ver el usuario', 1;");
            try
            {
                var r = await GuardarAsync(idDiagnostico, "P", Json("16:O:CARIES:P"));

                Assert.Equal(HttpStatusCode.OK, r.Codigo);
                Assert.Contains(OdontogramaADOController.MensajeErrorGenerico, r.Html);
                Assert.DoesNotContain("Detalle interno", r.Html);
                Assert.DoesNotContain("50003", r.Html);
            }
            finally
            {
                _bd.EjecutarEscalar("DROP TRIGGER dbo.tr_prueba_falla_editor;");
            }
        }

        [HechoIntegracion]
        public async Task Paciente_NoPuedeAbrirNiEnviarElEditor()
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2));

            var get = await GetAsync($"/OdontogramaADO/Editar/{idDiagnostico}", Roles.Paciente, idPaciente);
            var post = await EnviarAsync(HttpMethod.Post, $"/OdontogramaADO/Editar/{idDiagnostico}", Roles.Paciente, idPaciente,
                new() { ["Denticion"] = "P", ["MarcasJson"] = "[]" });

            Assert.Equal("/Home/AccessDenied", get.Destino);
            Assert.Equal("/Home/AccessDenied", post.Destino);
            Assert.Null(_repo.ObtenerPorDiagnostico(idDiagnostico));
        }
    }
}
