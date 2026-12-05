using System.Net;
using System.Text.RegularExpressions;
using ClinicaDentalDulceNombre.Controllers;
using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Helpers;
using ClinicaDentalDulceNombre.Tests.Autorizacion;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Fase 6: el odontograma integrado en el resto de la app, con la app real sobre la base temporal.
    // Diagnóstico (Create → editor, tarjeta en Details, errores sin detalles técnicos), ficha del
    // paciente, Perfil del paciente y menús del layout.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public sealed class OdontogramaIntegracionTests : IDisposable
    {
        private readonly BaseDatosTemporalFixture _bd;
        private readonly DatosPrueba _datos;
        private readonly OdontogramaADORepository _repo;
        private readonly FabricaAppBaseTemporal? _fabrica;
        private readonly HttpClient? _cliente;

        public OdontogramaIntegracionTests(BaseDatosTemporalFixture bd)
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

        private record Respuesta(HttpStatusCode Codigo, string? Destino, string Html);

        private async Task<Respuesta> EnviarAsync(HttpMethod metodo, string ruta, string rol = Roles.Doctor, int idUsuario = 7,
            HttpContent? contenido = null)
        {
            using var peticion = new HttpRequestMessage(metodo, ruta) { Content = contenido };
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoRol, rol);
            peticion.Headers.Add(FabricaAppPruebas.EncabezadoId, idUsuario.ToString());
            using var r = await _cliente!.SendAsync(peticion);
            var location = r.Headers.Location;
            var destino = location is null ? null : location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0];
            return new Respuesta(r.StatusCode, destino, WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
        }

        private Task<Respuesta> GetAsync(string ruta, string rol = Roles.Doctor, int idUsuario = 7) =>
            EnviarAsync(HttpMethod.Get, ruta, rol, idUsuario);

        private static string Token(Respuesta pagina)
        {
            var token = Regex.Match(pagina.Html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            Assert.False(string.IsNullOrEmpty(token), $"No se encontró el token antiforgery ({pagina.Codigo} {pagina.Destino})");
            return token;
        }

        // POST /DiagnosticoADO/Create. Va como multipart para poder adjuntar un archivo "ArchivoImagen" y
        // comprobar que se ignora (la imagen del diagnóstico se quitó; el formulario ya no es multipart).
        private async Task<Respuesta> CrearDiagnosticoAsync(int idCita, (string Nombre, byte[] Bytes)? adjunto = null)
        {
            var token = Token(await GetAsync("/DiagnosticoADO/Create"));
            var form = new MultipartFormDataContent
            {
                { new StringContent(token), "__RequestVerificationToken" },
                { new StringContent(idCita.ToString()), "IdCita" },
                { new StringContent("0"), "IdPaciente" },
                { new StringContent("0"), "IdDoctor" },
                // Sin tratamiento: es opcional desde la migración 005 (ver DiagnosticoSinTratamientoTests)
                { new StringContent(""), "IdTratamiento" },
                { new StringContent("Caries en 16"), "Comentario" }
            };
            if (adjunto is { } i)
                form.Add(new ByteArrayContent(i.Bytes), "ArchivoImagen", i.Nombre);
            return await EnviarAsync(HttpMethod.Post, "/DiagnosticoADO/Create", contenido: form);
        }

        private int? DiagnosticoDeCita(int idCita)
        {
            var id = _datos.Escalar("SELECT ISNULL((SELECT id_diagnostico FROM dbo.Diagnosticos WHERE id_cita = @c), 0)", ("@c", idCita));
            return id == 0 ? null : id;
        }

        // ---------- Diagnóstico → editor ----------

        [HechoIntegracion]
        public async Task CrearDiagnostico_RedirigeAlEditorDelOdontogramaConElAviso()
        {
            var idPaciente = _datos.CrearPaciente();
            var idCita = _datos.CrearCita(idPaciente, new DateTime(2026, 11, 25, 10, 0, 0));

            var r = await CrearDiagnosticoAsync(idCita);

            var idDiagnostico = DiagnosticoDeCita(idCita);
            Assert.NotNull(idDiagnostico);
            Assert.Equal(HttpStatusCode.Redirect, r.Codigo);
            Assert.Equal($"/OdontogramaADO/Editar/{idDiagnostico}", r.Destino);

            var editor = await GetAsync(r.Destino!);
            Assert.Contains("Diagnóstico creado. Registre ahora el odontograma de la consulta.", editor.Html);
            Assert.Contains("Registrar odontograma", editor.Html);
            // Cancelar en un odontograma nuevo vuelve al diagnóstico
            Assert.Contains($"href=\"/DiagnosticoADO/Details/{idDiagnostico}\"", editor.Html);
        }

        [HechoIntegracion]
        public async Task CrearDiagnostico_CitaInexistente_MuestraElErrorEnElFormularioYNoEnOtraPagina()
        {
            var r = await CrearDiagnosticoAsync(int.MaxValue);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("La cita seleccionada no existe.", r.Html);
            // Antes iba a TempData: el formulario no lo mostraba y aparecía en la página siguiente
            Assert.DoesNotContain("La cita seleccionada no existe.", (await GetAsync("/DiagnosticoADO")).Html);
        }

        [HechoIntegracion]
        public async Task CrearDiagnostico_CitaConDiagnostico_MuestraElErrorEnElFormulario()
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 26, 10, 0, 0));
            var idCita = _datos.Escalar("SELECT id_cita FROM dbo.Diagnosticos WHERE id_diagnostico = @d", ("@d", idDiagnostico));

            var r = await CrearDiagnosticoAsync(idCita);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Ya existe un diagnóstico para la cita seleccionada.", r.Html);
        }

        // ---------- Sin imagen del diagnóstico (el odontograma la reemplaza) ----------

        [HechoIntegracion]
        public async Task CrearDiagnostico_ConArchivoAdjunto_LoIgnoraYNoGuardaNingunArchivo()
        {
            var idCita = _datos.CrearCita(_datos.CrearPaciente(), new DateTime(2026, 11, 27, 10, 0, 0));
            var carpeta = Path.Combine(_fabrica!.Services.GetRequiredService<IWebHostEnvironment>().WebRootPath,
                "images", "diagnosticos");
            var archivosAntes = Directory.Exists(carpeta) ? Directory.GetFiles(carpeta).Length : -1;

            // Antes se guardaba en wwwroot (público sin sesión); ahora el campo no existe en el modelo
            var r = await CrearDiagnosticoAsync(idCita, ("radiografia.png", new byte[] { 0x89, 0x50, 0x4E, 0x47 }));

            var idDiagnostico = DiagnosticoDeCita(idCita);
            Assert.NotNull(idDiagnostico);
            Assert.Equal($"/OdontogramaADO/Editar/{idDiagnostico}", r.Destino);
            Assert.Equal(0, _datos.Escalar(
                "SELECT COUNT(*) FROM dbo.Diagnosticos WHERE id_diagnostico = @d AND imagen IS NOT NULL", ("@d", idDiagnostico!.Value)));
            Assert.Equal(archivosAntes, Directory.Exists(carpeta) ? Directory.GetFiles(carpeta).Length : -1);
        }

        [HechoIntegracion]
        public async Task FormulariosDeDiagnostico_NoTienenCampoDeImagen()
        {
            var idDiagnostico = _datos.CrearDiagnostico(_datos.CrearPaciente(), new DateTime(2026, 11, 29, 10, 0, 0));

            foreach (var ruta in new[] { "/DiagnosticoADO/Create", $"/DiagnosticoADO/Edit/{idDiagnostico}" })
            {
                var r = await GetAsync(ruta);
                Assert.Equal(HttpStatusCode.OK, r.Codigo);
                Assert.DoesNotContain("type=\"file\"", r.Html);
                Assert.DoesNotContain("multipart/form-data", r.Html);
                Assert.DoesNotContain("ArchivoImagen", r.Html);
                Assert.DoesNotContain("eliminarImagen", r.Html);
            }
        }

        [HechoIntegracion]
        public async Task DiagnosticoConImagenAntiguaEnLaBase_NoLaMuestraEnNingunaVista()
        {
            // La columna Diagnosticos.imagen sigue en la base (se quitará en una migración futura):
            // una ruta guardada por la versión anterior no debe aparecer en ninguna vista
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 30, 10, 0, 0));
            const string rutaVieja = "/images/diagnosticos/imagen-vieja-de-prueba.png";
            _bd.EjecutarEscalar($"UPDATE dbo.Diagnosticos SET imagen = '{rutaVieja}' WHERE id_diagnostico = {idDiagnostico}");

            foreach (var ruta in new[] { "/DiagnosticoADO", $"/DiagnosticoADO/Details/{idDiagnostico}",
                         $"/DiagnosticoADO/Edit/{idDiagnostico}", $"/PacienteADO/Details/{idPaciente}" })
            {
                var r = await GetAsync(ruta);
                Assert.Equal(HttpStatusCode.OK, r.Codigo);
                Assert.DoesNotContain("imagen-vieja-de-prueba", r.Html);
                Assert.DoesNotContain("Imagen Asociada", r.Html);
            }
        }

        [HechoIntegracion]
        public async Task CrearDiagnostico_ErrorDeLaBase_MensajeGenericoSinDetalles()
        {
            var idCita = _datos.CrearCita(_datos.CrearPaciente(), new DateTime(2026, 11, 28, 10, 0, 0));
            _bd.EjecutarEscalar(
                "CREATE TRIGGER dbo.tr_prueba_falla_diagnostico ON dbo.Diagnosticos AFTER INSERT AS " +
                "THROW 50004, N'Detalle interno que no debe ver el usuario', 1;");
            try
            {
                var r = await CrearDiagnosticoAsync(idCita);

                Assert.Equal(HttpStatusCode.OK, r.Codigo);
                Assert.Contains(DiagnosticoADOController.MensajeErrorGuardar, r.Html);
                Assert.DoesNotContain("Detalle interno", r.Html);
                Assert.DoesNotContain("50004", r.Html);
            }
            finally
            {
                _bd.EjecutarEscalar("DROP TRIGGER dbo.tr_prueba_falla_diagnostico;");
            }
            Assert.Null(DiagnosticoDeCita(idCita));
        }

        // ---------- tarjeta del odontograma en Details del diagnóstico ----------

        [HechoIntegracion]
        public async Task DetallesDiagnostico_SinOdontograma_OfreceRegistrarlo()
        {
            var idPaciente = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 2));

            var r = await GetAsync($"/DiagnosticoADO/Details/{idDiagnostico}");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Esta consulta todavía no tiene odontograma.", r.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Editar/{idDiagnostico}\"", r.Html);
            Assert.Contains($"href=\"/PacienteADO/Details/{idPaciente}\"", r.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Historial/{idPaciente}\"", r.Html);
        }

        [HechoIntegracion]
        public async Task DetallesDiagnostico_ConOdontograma_MuestraVerYEditarSoloDentroDelPlazo()
        {
            var idDiagnostico = _datos.CrearDiagnostico();
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P;17:O:CARIES:P;21::CORONA:T"), "Prueba");
            var editar = $"href=\"/OdontogramaADO/Editar/{idDiagnostico}\"";

            var dentro = await GetAsync($"/DiagnosticoADO/Details/{idDiagnostico}");
            _datos.EnvejecerOdontograma(creado.IdOdontograma!.Value, 24 * 60);
            var fuera = await GetAsync($"/DiagnosticoADO/Details/{idDiagnostico}");

            Assert.Contains($"href=\"/OdontogramaADO/Ver/{creado.IdOdontograma}\"", dentro.Html);
            Assert.Contains("2 por tratar", dentro.Html);
            Assert.Contains("1 tratado(s)/existente(s)", dentro.Html);
            Assert.Contains(editar, dentro.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Ver/{creado.IdOdontograma}\"", fuera.Html);
            Assert.DoesNotContain(editar, fuera.Html);
        }

        // ---------- ficha del paciente ----------

        [HechoIntegracion]
        public async Task FichaDelPaciente_MuestraDatosDiagnosticosYUltimoOdontograma()
        {
            var idPaciente = _datos.CrearPaciente();
            _bd.EjecutarEscalar($"UPDATE dbo.Pacientes SET cedula = '105230456', fecha_nacimiento = '1990-03-15', telefono = '8888-0000' WHERE id_paciente = {idPaciente}");
            var conOdontograma = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 6, 1, 8, 0, 0), "Dra. Ana Mora");
            var sinOdontograma = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 11, 3, 8, 0, 0), "Dra. Ana Mora");
            var creado = _repo.Guardar(conOdontograma, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");

            var r = await GetAsync($"/PacienteADO/Details/{idPaciente}");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains(DatosPrueba.NombrePaciente, r.Html);
            Assert.Contains("1-0523-0456", r.Html);
            Assert.Contains("15/03/1990", r.Html);
            Assert.Contains("8888-0000", r.Html);
            Assert.Contains("Diagnósticos</strong> <span class=\"text-muted\">(2)", r.Html);
            Assert.Contains("Dra. Ana Mora", r.Html);
            Assert.DoesNotContain("Dr(a). Dra.", r.Html);
            // Último odontograma dibujado y accesos
            Assert.Contains("data-diente=\"16\"", r.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Ver/{creado.IdOdontograma}\"", r.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Historial/{idPaciente}\"", r.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Editar/{sinOdontograma}\"", r.Html);
            Assert.DoesNotContain($"href=\"/OdontogramaADO/Editar/{conOdontograma}\"", r.Html);
            Assert.Contains($"href=\"/DiagnosticoADO/Details/{sinOdontograma}\"", r.Html);
        }

        [HechoIntegracion]
        public async Task FichaDelPaciente_SinHistorial_LoIndica()
        {
            var idPaciente = _datos.CrearPaciente();

            var r = await GetAsync($"/PacienteADO/Details/{idPaciente}");

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("Este paciente todavía no tiene odontogramas.", r.Html);
            Assert.Contains("Sin diagnósticos registrados.", r.Html);
            Assert.DoesNotContain("data-diente=", r.Html);
        }

        [HechoIntegracion]
        public async Task FichaDelPaciente_Inexistente_Devuelve404()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await GetAsync($"/PacienteADO/Details/{int.MaxValue}")).Codigo);
        }

        [HechoIntegracion]
        public async Task ListadoDePacientes_EnlazaALaFicha()
        {
            var idPaciente = _datos.CrearPaciente();

            Assert.Contains($"href=\"/PacienteADO/Details/{idPaciente}\"", (await GetAsync("/PacienteADO")).Html);
        }

        [HechoIntegracion]
        public async Task HistorialDelPersonal_VuelveALaFicha()
        {
            var idPaciente = _datos.CrearPaciente();

            Assert.Contains($"href=\"/PacienteADO/Details/{idPaciente}\"", (await GetAsync($"/OdontogramaADO/Historial/{idPaciente}")).Html);
        }

        // ---------- Perfil y menús ----------

        // El perfil busca al usuario por el email de la sesión (FabricaAppPruebas usa prueba@ejemplo.com)
        private int PacienteDelPerfil() => _datos.Escalar(
            "IF NOT EXISTS (SELECT 1 FROM dbo.Pacientes WHERE email = 'prueba@ejemplo.com') " +
            "INSERT INTO dbo.Pacientes (id_rol, nombre, email, activo) " +
            "SELECT TOP 1 id_rol, N'Paciente del perfil', 'prueba@ejemplo.com', 1 FROM dbo.Roles WHERE nombre_rol = 'Paciente'; " +
            "SELECT id_paciente FROM dbo.Pacientes WHERE email = 'prueba@ejemplo.com'");

        [HechoIntegracion]
        public async Task PerfilDelPaciente_MuestraSusOdontogramas()
        {
            _datos.CrearPaciente(); // asegura el rol Paciente
            var idPaciente = PacienteDelPerfil();
            var antes = (await GetAsync("/Perfil", Roles.Paciente, idPaciente)).Html;
            var anteriores = _repo.ListarPorPaciente(idPaciente).Count;
            var idDiagnostico = _datos.CrearDiagnostico(idPaciente, new DateTime(2026, 12, 1, 9, 0, 0));
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P;21::CORONA:T"), "Prueba");

            var r = await GetAsync("/Perfil", Roles.Paciente, idPaciente);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.Contains("data-perfil-odontogramas", r.Html);
            Assert.Contains($"href=\"/OdontogramaADO/Ver/{creado.IdOdontograma}\"", r.Html);
            Assert.Contains($"Ver todos ({anteriores + 1})", r.Html);
            Assert.Contains("1 por tratar", r.Html);
            if (anteriores == 0)
                Assert.Contains("Todavía no tiene odontogramas registrados.", antes);
        }

        [HechoIntegracion]
        public async Task PerfilDelPaciente_UsaElIdDeLaSesionNoElEmail()
        {
            _datos.CrearPaciente();
            PacienteDelPerfil();
            var otro = _datos.CrearPaciente();
            var idDiagnostico = _datos.CrearDiagnostico(otro, new DateTime(2026, 12, 2, 9, 0, 0));
            var creado = _repo.Guardar(idDiagnostico, "P", null, DatosPrueba.Marcas("16:O:CARIES:P"), "Prueba");

            // Sesión de otro paciente con el mismo email de prueba: ve los odontogramas de su id
            var r = await GetAsync("/Perfil", Roles.Paciente, otro);

            Assert.Contains($"href=\"/OdontogramaADO/Ver/{creado.IdOdontograma}\"", r.Html);
        }

        [HechoIntegracion]
        public async Task PerfilDelPersonal_NoMuestraMisOdontogramas()
        {
            _datos.CrearPaciente();
            PacienteDelPerfil();

            var r = await GetAsync("/Perfil", Roles.Doctor);

            Assert.Equal(HttpStatusCode.OK, r.Codigo);
            Assert.DoesNotContain("data-perfil-odontogramas", r.Html);
        }

        [HechoIntegracion]
        public async Task Menu_MisOdontogramasSoloParaElPaciente_YLogoDelMenuLateral()
        {
            var idPaciente = _datos.CrearPaciente();

            var paciente = await GetAsync("/OdontogramaADO/MisOdontogramas", Roles.Paciente, idPaciente);
            var doctor = await GetAsync("/DiagnosticoADO", Roles.Doctor);

            // Encabezado y menú lateral
            Assert.Equal(2, Regex.Matches(paciente.Html, "href=\"/OdontogramaADO/MisOdontogramas\"").Count);
            Assert.DoesNotContain("href=\"/OdontogramaADO/MisOdontogramas\"", doctor.Html);
            Assert.Matches("<img src=\"/images/logo.jpg[^\"]*\" alt=\"[^\"]+\" class=\"logo-sidebar\"", doctor.Html);
            Assert.DoesNotContain("logo.png", doctor.Html);
        }
    }
}
