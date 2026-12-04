using System.Data;
using Microsoft.Data.SqlClient;

namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Migración 004: catálogos, tablas y procedimientos del odontograma, probados en la base temporal.
    [Collection(ColeccionBaseDatosTemporal.Nombre)]
    [Trait("Categoria", "Integracion")]
    public class Migracion004OdontogramaTests
    {
        private readonly BaseDatosTemporalFixture _bd;

        public Migracion004OdontogramaTests(BaseDatosTemporalFixture bd) => _bd = bd;

        // ---------- datos de prueba ----------

        private record Marca(byte Diente, string? Cara, string Estado, string Situacion, string? Nota = null);

        private record ResultadoGuardar(int Respuesta, int? IdOdontograma, string? MensajeError);

        // Formato compacto "diente:cara:estado:situacion;..." (cara vacía = diente completo)
        private static List<Marca> Marcas(string texto) =>
            texto.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(m => m.Split(':'))
                .Select(p => new Marca(byte.Parse(p[0]), p[1].Length == 0 ? null : p[1], p[2], p[3]))
                .ToList();

        private int Escalar(string sql, params (string Nombre, object? Valor)[] parametros)
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(sql, conexion);
            foreach (var (nombre, valor) in parametros) cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private int CrearPaciente()
        {
            var sufijo = Guid.NewGuid().ToString("N")[..12];
            var idRol = Escalar(
                "IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE nombre_rol = 'Paciente') " +
                "INSERT INTO dbo.Roles (nombre_rol) VALUES ('Paciente'); " +
                "SELECT id_rol FROM dbo.Roles WHERE nombre_rol = 'Paciente'");
            return Escalar(
                "INSERT INTO dbo.Pacientes (id_rol, nombre, email, activo) OUTPUT inserted.id_paciente " +
                "VALUES (@rol, 'Paciente odontograma', @email, 1)",
                ("@rol", idRol), ("@email", $"odo.{sufijo}@prueba.local"));
        }

        // Crea doctor, tratamiento, cita completada y diagnóstico; devuelve el id del diagnóstico
        private int CrearDiagnostico(int idPaciente, DateTime fechaCita)
        {
            var sufijo = Guid.NewGuid().ToString("N")[..12];
            var idRol = Escalar(
                "IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE nombre_rol = 'Doctor') " +
                "INSERT INTO dbo.Roles (nombre_rol) VALUES ('Doctor'); " +
                "SELECT id_rol FROM dbo.Roles WHERE nombre_rol = 'Doctor'");
            var idDoctor = Escalar(
                "INSERT INTO dbo.Doctores (id_rol, nombre, email, activo) OUTPUT inserted.id_doctor " +
                "VALUES (@rol, 'Doctor odontograma', @email, 1)",
                ("@rol", idRol), ("@email", $"doc.{sufijo}@prueba.local"));
            var idTratamiento = Escalar(
                "INSERT INTO dbo.Tratamientos (nombre_tratamiento) OUTPUT inserted.id_tratamiento VALUES ('Revisión')");
            var idCita = Escalar(
                "INSERT INTO dbo.Citas (id_paciente, id_doctor, fecha_hora, motivo, estado) OUTPUT inserted.id_cita " +
                "VALUES (@p, @d, @f, 'Control', 'completada')",
                ("@p", idPaciente), ("@d", idDoctor), ("@f", fechaCita));
            return Escalar(
                "INSERT INTO dbo.Diagnosticos (id_cita, id_paciente, id_doctor, id_tratamiento, fecha_diagnostico) " +
                "OUTPUT inserted.id_diagnostico VALUES (@c, @p, @d, @t, GETDATE())",
                ("@c", idCita), ("@p", idPaciente), ("@d", idDoctor), ("@t", idTratamiento));
        }

        private int CrearDiagnostico() => CrearDiagnostico(CrearPaciente(), new DateTime(2026, 11, 20, 9, 0, 0));

        private ResultadoGuardar Guardar(int idDiagnostico, string denticion, IEnumerable<Marca> marcas, string? observaciones = null)
        {
            var tabla = new DataTable();
            tabla.Columns.Add("numero_diente", typeof(byte));
            tabla.Columns.Add("cara", typeof(string));
            tabla.Columns.Add("codigo_estado", typeof(string));
            tabla.Columns.Add("situacion", typeof(string));
            tabla.Columns.Add("nota", typeof(string));
            foreach (var m in marcas)
                tabla.Rows.Add(m.Diente, (object?)m.Cara ?? DBNull.Value, m.Estado, m.Situacion, (object?)m.Nota ?? DBNull.Value);

            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand("dbo.sp_guardar_odontograma", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@p_id_diagnostico", idDiagnostico);
            cmd.Parameters.AddWithValue("@p_denticion", denticion);
            cmd.Parameters.AddWithValue("@p_observaciones", (object?)observaciones ?? DBNull.Value);
            var detalle = cmd.Parameters.AddWithValue("@p_detalle", tabla);
            detalle.SqlDbType = SqlDbType.Structured;
            detalle.TypeName = "dbo.TipoOdontogramaDetalle";
            var id = cmd.Parameters.Add(new SqlParameter("@p_id_odontograma", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var respuesta = cmd.Parameters.Add(new SqlParameter("@p_respuesta", SqlDbType.Int) { Direction = ParameterDirection.Output });
            var mensaje = cmd.Parameters.Add(new SqlParameter("@p_mensaje_error", SqlDbType.NVarChar, 4000) { Direction = ParameterDirection.Output });
            cmd.ExecuteNonQuery();

            return new ResultadoGuardar(
                (int)respuesta.Value,
                id.Value is int i ? i : null,
                mensaje.Value as string);
        }

        // Cabecera (columna → valor) y marcas de sp_obtener_odontograma
        private (Dictionary<string, object?>? Cabecera, List<Marca> Marcas) Obtener(int? idOdontograma = null, int? idDiagnostico = null)
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand("dbo.sp_obtener_odontograma", conexion) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@p_id_odontograma", (object?)idOdontograma ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p_id_diagnostico", (object?)idDiagnostico ?? DBNull.Value);
            using var lector = cmd.ExecuteReader();

            Dictionary<string, object?>? cabecera = null;
            if (lector.Read())
            {
                cabecera = Enumerable.Range(0, lector.FieldCount)
                    .ToDictionary(lector.GetName, i => lector.IsDBNull(i) ? null : lector.GetValue(i));
            }
            Assert.True(lector.NextResult());
            var marcas = new List<Marca>();
            while (lector.Read())
            {
                marcas.Add(new Marca(lector.GetByte(0), lector.IsDBNull(1) ? null : lector.GetString(1),
                    lector.GetString(2), lector.GetString(3), lector.IsDBNull(4) ? null : lector.GetString(4)));
            }
            return (cabecera, marcas);
        }

        private List<Dictionary<string, object?>> Filas(string procedimiento, params (string, object)[] parametros)
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(procedimiento, conexion) { CommandType = CommandType.StoredProcedure };
            foreach (var (nombre, valor) in parametros) cmd.Parameters.AddWithValue(nombre, valor);
            using var lector = cmd.ExecuteReader();
            var filas = new List<Dictionary<string, object?>>();
            while (lector.Read())
            {
                filas.Add(Enumerable.Range(0, lector.FieldCount)
                    .ToDictionary(lector.GetName, i => lector.IsDBNull(i) ? null : lector.GetValue(i)));
            }
            return filas;
        }

        private void EnvejecerOdontograma(int idOdontograma, int minutos) =>
            _bd.EjecutarEscalar(
                $"UPDATE dbo.Odontogramas SET fecha_registro = DATEADD(MINUTE, -{minutos}, GETDATE()) WHERE id_odontograma = {idOdontograma}");

        // ---------- catálogos ----------

        [HechoIntegracion]
        public void CatalogoDientes_Tiene52DientesFdi()
        {
            var esperados = new[] { 1, 2, 3, 4 }.SelectMany(c => Enumerable.Range(1, 8).Select(p => c * 10 + p))
                .Concat(new[] { 5, 6, 7, 8 }.SelectMany(c => Enumerable.Range(1, 5).Select(p => c * 10 + p)))
                .OrderBy(n => n).ToList();

            var filas = new List<int>();
            using (var conexion = _bd.AbrirConexion())
            using (var cmd = new SqlCommand("SELECT numero_diente FROM dbo.OdontogramaDientes ORDER BY numero_diente", conexion))
            using (var lector = cmd.ExecuteReader())
                while (lector.Read()) filas.Add(lector.GetByte(0));

            Assert.Equal(esperados, filas);
            Assert.Equal(32, _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.OdontogramaDientes WHERE denticion = 'P'"));
            Assert.Equal(20, _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.OdontogramaDientes WHERE denticion = 'T'"));
        }

        [TeoriaIntegracion]
        [InlineData(11, "P", "S", "incisivo")]
        [InlineData(13, "P", "S", "canino")]
        [InlineData(24, "P", "S", "premolar")]
        [InlineData(36, "P", "I", "molar")]
        [InlineData(48, "P", "I", "molar")]
        [InlineData(52, "T", "S", "incisivo")]
        [InlineData(63, "T", "S", "canino")]
        [InlineData(74, "T", "I", "molar")]
        [InlineData(85, "T", "I", "molar")]
        public void CatalogoDientes_ClasificaCadaDiente(int diente, string denticion, string maxilar, string grupo)
        {
            using var conexion = _bd.AbrirConexion();
            using var cmd = new SqlCommand(
                "SELECT denticion, maxilar, grupo FROM dbo.OdontogramaDientes WHERE numero_diente = @n", conexion);
            cmd.Parameters.AddWithValue("@n", diente);
            using var lector = cmd.ExecuteReader();

            Assert.True(lector.Read());
            Assert.Equal((denticion, maxilar, grupo), (lector.GetString(0), lector.GetString(1), lector.GetString(2)));
        }

        [HechoIntegracion]
        public void CatalogoEstados_TieneLosNueveEstadosConSuAmbitoYSituacionFija()
        {
            var filas = Filas("dbo.sp_listar_catalogo_odontograma");

            var esperado = new (string Codigo, string Nombre, string Ambito, string? Fija)[]
            {
                ("CARIES", "Caries", "C", "P"),
                ("OBTURACION", "Obturación", "C", null),
                ("SELLANTE", "Sellante", "C", null),
                ("FRACTURA", "Fractura", "C", "P"),
                ("AUSENTE", "Ausente", "D", "T"),
                ("EXTRACCION_INDICADA", "Extracción indicada", "D", "P"),
                ("CORONA", "Corona", "D", null),
                ("ENDODONCIA", "Endodoncia", "D", null),
                ("IMPLANTE", "Implante", "D", null),
            };
            Assert.Equal(esperado, filas.Select(f => ((string)f["codigo_estado"]!, (string)f["nombre"]!,
                (string)f["ambito"]!, (string?)f["situacion_fija"])).ToArray());
        }

        // OdontogramaHelper repite los catálogos en C#: deben coincidir con la base
        [HechoIntegracion]
        public void CatalogosDeOdontogramaHelper_CoincidenConLaBase()
        {
            var dientesBase = new List<(int, int, int, string, string, string)>();
            using (var conexion = _bd.AbrirConexion())
            using (var cmd = new SqlCommand(
                "SELECT numero_diente, cuadrante, posicion, denticion, maxilar, grupo FROM dbo.OdontogramaDientes ORDER BY numero_diente", conexion))
            using (var lector = cmd.ExecuteReader())
                while (lector.Read())
                    dientesBase.Add((lector.GetByte(0), lector.GetByte(1), lector.GetByte(2),
                        lector.GetString(3), lector.GetString(4), lector.GetString(5)));

            var estadosBase = Filas("dbo.sp_listar_catalogo_odontograma")
                .Select(f => new Models.EstadoOdontograma((string)f["codigo_estado"]!, (string)f["nombre"]!,
                    (string)f["ambito"]!, (string?)f["situacion_fija"]));

            Assert.Equal(dientesBase, Helpers.OdontogramaHelper.Dientes.OrderBy(d => d.Numero)
                .Select(d => (d.Numero, d.Cuadrante, d.Posicion, d.Denticion, d.Maxilar, d.Grupo)));
            Assert.Equal(estadosBase, Helpers.OdontogramaHelper.Estados);
        }

        // ---------- sp_guardar_odontograma ----------

        [HechoIntegracion]
        public void Guardar_CreaElOdontogramaConSusMarcas()
        {
            var idDiagnostico = CrearDiagnostico();

            var r = Guardar(idDiagnostico, "M", new[]
            {
                new Marca(16, "O", "CARIES", "P", "  profunda  "),
                new Marca(16, "M", "OBTURACION", "T"),
                new Marca(21, null, "CORONA", "T"),
                new Marca(55, "V", "SELLANTE", "T"),
                new Marca(48, null, "AUSENTE", "T"),
            }, observaciones: "  Control en 6 meses  ");

            Assert.Equal(1, r.Respuesta);
            Assert.NotNull(r.IdOdontograma);
            Assert.Null(r.MensajeError);

            var (cabecera, marcas) = Obtener(idOdontograma: r.IdOdontograma);
            Assert.NotNull(cabecera);
            Assert.Equal(idDiagnostico, cabecera!["id_diagnostico"]);
            Assert.Equal("M", cabecera["denticion"]);
            Assert.Equal("Control en 6 meses", cabecera["observaciones"]);
            Assert.Null(cabecera["fecha_modificacion"]);
            Assert.Equal(5, marcas.Count);
            Assert.Contains(new Marca(16, "O", "CARIES", "P", "profunda"), marcas);
            Assert.Contains(new Marca(48, null, "AUSENTE", "T"), marcas);
        }

        [HechoIntegracion]
        public void Guardar_SinMarcasEsValido()
        {
            var r = Guardar(CrearDiagnostico(), "P", Array.Empty<Marca>());

            Assert.Equal(1, r.Respuesta);
            Assert.Empty(Obtener(idOdontograma: r.IdOdontograma).Marcas);
        }

        [HechoIntegracion]
        public void Guardar_DentroDelPlazo_ActualizaYReemplazaLasMarcas()
        {
            var idDiagnostico = CrearDiagnostico();
            var creado = Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P;21::CORONA:P"));

            var actualizado = Guardar(idDiagnostico, "P", Marcas("16:O:OBTURACION:T"), "Corregido");

            Assert.Equal(2, actualizado.Respuesta);
            Assert.Equal(creado.IdOdontograma, actualizado.IdOdontograma);
            var (cabecera, marcas) = Obtener(idDiagnostico: idDiagnostico);
            Assert.Equal("Corregido", cabecera!["observaciones"]);
            Assert.NotNull(cabecera["fecha_modificacion"]);
            Assert.Equal(new[] { new Marca(16, "O", "OBTURACION", "T") }, marcas);
            Assert.Equal(1, _bd.EjecutarEscalar($"SELECT COUNT(*) FROM dbo.Odontogramas WHERE id_diagnostico = {idDiagnostico}"));
        }

        [HechoIntegracion]
        public void Guardar_Con23h59mDeAntiguedad_TodaviaSePuedeEditar()
        {
            var idDiagnostico = CrearDiagnostico();
            var creado = Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P"));
            EnvejecerOdontograma(creado.IdOdontograma!.Value, 23 * 60 + 59);

            Assert.Equal(2, Guardar(idDiagnostico, "P", Marcas("16:O:OBTURACION:T")).Respuesta);
            Assert.Equal(true, Obtener(idDiagnostico: idDiagnostico).Cabecera!["editable"]);
        }

        [HechoIntegracion]
        public void Guardar_Con24hDeAntiguedad_DevuelveMenos3YNoCambiaNada()
        {
            var idDiagnostico = CrearDiagnostico();
            var creado = Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P"), "Original");
            EnvejecerOdontograma(creado.IdOdontograma!.Value, 24 * 60);

            var r = Guardar(idDiagnostico, "T", Marcas("55:O:OBTURACION:T"), "Cambiado");

            Assert.Equal(-3, r.Respuesta);
            Assert.Null(r.MensajeError);
            var (cabecera, marcas) = Obtener(idDiagnostico: idDiagnostico);
            Assert.Equal(false, cabecera!["editable"]);
            Assert.Equal("P", cabecera["denticion"]);
            Assert.Equal("Original", cabecera["observaciones"]);
            Assert.Null(cabecera["fecha_modificacion"]);
            Assert.Equal(new[] { new Marca(16, "O", "CARIES", "P") }, marcas);
            Assert.Equal(0, _bd.EjecutarEscalar("SELECT @@TRANCOUNT"));
        }

        [HechoIntegracion]
        public void Guardar_DiagnosticoInexistente_DevuelveMenos2()
        {
            var r = Guardar(int.MaxValue, "P", Marcas("16:O:CARIES:P"));

            Assert.Equal(-2, r.Respuesta);
            Assert.Null(r.IdOdontograma);
        }

        [TeoriaIntegracion]
        [InlineData("X", "16:O:CARIES:P")]                       // dentición inválida
        [InlineData("P", "19::CORONA:T")]                        // diente inexistente
        [InlineData("P", "16:O:DESCONOCIDO:P")]                  // estado inexistente
        [InlineData("P", "16::CARIES:P")]                        // estado de cara sin cara
        [InlineData("P", "16:X:CARIES:P")]                       // cara inválida
        [InlineData("P", "16:O:CORONA:T")]                       // estado de diente con cara
        [InlineData("P", "16:O:CARIES:T")]                       // caries siempre por tratar
        [InlineData("P", "16:O:FRACTURA:T")]                     // fractura siempre por tratar
        [InlineData("P", "16::EXTRACCION_INDICADA:T")]           // extracción indicada siempre por tratar
        [InlineData("P", "16::AUSENTE:P")]                       // ausente siempre existente
        [InlineData("P", "16:O:OBTURACION:X")]                   // situación inválida
        [InlineData("P", "55:O:OBTURACION:T")]                   // temporal en dentición permanente
        [InlineData("T", "16:O:OBTURACION:T")]                   // permanente en dentición temporal
        [InlineData("P", "16:O:CARIES:P;16:O:CARIES:P")]         // marca repetida
        [InlineData("P", "16::AUSENTE:T;16:O:CARIES:P")]         // diente ausente con otra marca
        [InlineData("P", "16::AUSENTE:T;16::IMPLANTE:T")]        // ausente con implante: se registra solo el implante
        public void Guardar_DatosInvalidos_DevuelveMenos4YNoGuardaNada(string denticion, string marcas)
        {
            var idDiagnostico = CrearDiagnostico();

            var r = Guardar(idDiagnostico, denticion, Marcas(marcas));

            Assert.Equal(-4, r.Respuesta);
            Assert.Null(r.IdOdontograma);
            Assert.Equal(0, _bd.EjecutarEscalar($"SELECT COUNT(*) FROM dbo.Odontogramas WHERE id_diagnostico = {idDiagnostico}"));
        }

        [HechoIntegracion]
        public void Guardar_DatosInvalidosAlEditar_NoTocaElOdontogramaExistente()
        {
            var idDiagnostico = CrearDiagnostico();
            Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P"));

            Assert.Equal(-4, Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:T")).Respuesta);
            Assert.Equal(new[] { new Marca(16, "O", "CARIES", "P") }, Obtener(idDiagnostico: idDiagnostico).Marcas);
        }

        [HechoIntegracion]
        public void Guardar_ErrorReal_DevuelveMenos1ConElDetalleYHaceRollback()
        {
            var idDiagnostico = CrearDiagnostico();
            // Un trigger que falla provoca un error real dentro de la transacción del procedimiento
            _bd.EjecutarEscalar(
                "CREATE TRIGGER dbo.tr_prueba_falla_odontograma ON dbo.OdontogramaDetalle AFTER INSERT AS " +
                "THROW 50001, N'Falla provocada por la prueba', 1;");
            try
            {
                var r = Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P"));

                Assert.Equal(-1, r.Respuesta);
                Assert.Null(r.IdOdontograma);
                Assert.Matches(@"^Error 50001 en (dbo\.)?tr_prueba_falla_odontograma, línea \d+: Falla provocada por la prueba$", r.MensajeError);
                Assert.Equal(0, _bd.EjecutarEscalar($"SELECT COUNT(*) FROM dbo.Odontogramas WHERE id_diagnostico = {idDiagnostico}"));
            }
            finally
            {
                _bd.EjecutarEscalar("DROP TRIGGER dbo.tr_prueba_falla_odontograma;");
            }
        }

        [HechoIntegracion]
        public void Tabla_NoPermiteDosOdontogramasParaElMismoDiagnostico()
        {
            var idDiagnostico = CrearDiagnostico();
            Guardar(idDiagnostico, "P", Array.Empty<Marca>());

            var ex = Assert.Throws<SqlException>(() => _bd.EjecutarEscalar(
                $"INSERT INTO dbo.Odontogramas (id_diagnostico, denticion) VALUES ({idDiagnostico}, 'P')"));
            Assert.Equal(2627, ex.Number); // violación de UNIQUE
        }

        // ---------- sp_obtener_odontograma ----------

        [HechoIntegracion]
        public void Obtener_DevuelveCabeceraConPacienteDoctorCitaYPlazo()
        {
            var idPaciente = CrearPaciente();
            var fechaCita = new DateTime(2026, 10, 5, 14, 30, 0);
            var idDiagnostico = CrearDiagnostico(idPaciente, fechaCita);
            var creado = Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P"));

            var porId = Obtener(idOdontograma: creado.IdOdontograma).Cabecera!;
            var porDiagnostico = Obtener(idDiagnostico: idDiagnostico).Cabecera!;

            Assert.Equal(porId, porDiagnostico);
            Assert.Equal(idPaciente, porId["id_paciente"]);
            Assert.Equal("Paciente odontograma", porId["paciente_nombre"]);
            Assert.Equal("Doctor odontograma", porId["doctor_nombre"]);
            Assert.Equal(fechaCita, porId["fecha_cita"]);
            Assert.Equal(true, porId["editable"]);
            Assert.Equal(((DateTime)porId["fecha_registro"]!).AddHours(24), porId["editable_hasta"]);
        }

        [HechoIntegracion]
        public void Obtener_Inexistente_DevuelveCabeceraVaciaYSinMarcas()
        {
            var (cabecera, marcas) = Obtener(idOdontograma: int.MaxValue);
            Assert.Null(cabecera);
            Assert.Empty(marcas);

            var diagnosticoSinOdontograma = Obtener(idDiagnostico: CrearDiagnostico());
            Assert.Null(diagnosticoSinOdontograma.Cabecera);
        }

        // ---------- sp_listar_odontogramas_por_paciente ----------

        [HechoIntegracion]
        public void ListarPorPaciente_OrdenaPorFechaDeCitaYSoloDevuelveLosDelPaciente()
        {
            var idPaciente = CrearPaciente();
            var diagnosticoReciente = CrearDiagnostico(idPaciente, new DateTime(2026, 9, 1));
            var diagnosticoAntiguo = CrearDiagnostico(idPaciente, new DateTime(2026, 3, 1));
            var otroPaciente = CrearDiagnostico();

            // Se registra primero el de la cita reciente: el orden debe seguir la fecha de la cita
            var reciente = Guardar(diagnosticoReciente, "P", Marcas("16:O:CARIES:P;17:O:FRACTURA:P;21::CORONA:T"));
            var antiguo = Guardar(diagnosticoAntiguo, "P", Marcas("16:O:OBTURACION:T"));
            Guardar(otroPaciente, "P", Marcas("11:O:CARIES:P"));

            var filas = Filas("dbo.sp_listar_odontogramas_por_paciente", ("@p_id_paciente", idPaciente));

            Assert.Equal(new[] { reciente.IdOdontograma, antiguo.IdOdontograma }, filas.Select(f => (int?)f["id_odontograma"]));
            Assert.Equal(2, filas[0]["marcas_por_tratar"]);
            Assert.Equal(1, filas[0]["marcas_tratadas"]);
            Assert.Equal(0, filas[1]["marcas_por_tratar"]);
            Assert.Equal(1, filas[1]["marcas_tratadas"]);
            Assert.Equal(true, filas[0]["editable"]);
        }

        [HechoIntegracion]
        public void ListarPorPaciente_SinOdontogramas_DevuelveVacio()
        {
            Assert.Empty(Filas("dbo.sp_listar_odontogramas_por_paciente", ("@p_id_paciente", CrearPaciente())));
        }

        // ---------- script repetible ----------

        [HechoIntegracion]
        public void Migraciones_SePuedenEjecutarDeNuevoSinPerderDatos()
        {
            var idDiagnostico = CrearDiagnostico();
            var creado = Guardar(idDiagnostico, "P", Marcas("16:O:CARIES:P"), "Antes de re-ejecutar");

            foreach (var ruta in BaseDatosTemporalFixture.RutasMigraciones())
                _bd.AplicarScript(ruta);

            Assert.Equal(52, _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.OdontogramaDientes"));
            Assert.Equal(9, _bd.EjecutarEscalar("SELECT COUNT(*) FROM dbo.OdontogramaEstados"));
            var (cabecera, marcas) = Obtener(idOdontograma: creado.IdOdontograma);
            Assert.Equal("Antes de re-ejecutar", cabecera!["observaciones"]);
            Assert.Equal(new[] { new Marca(16, "O", "CARIES", "P") }, marcas);
        }
    }
}
