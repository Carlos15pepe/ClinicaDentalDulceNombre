namespace ClinicaDentalDulceNombre.Tests.Integracion
{
    // Pruebas unitarias (sin base de datos) de la preparación de scripts
    public class ScriptSqlTests
    {
        [Fact]
        public void NuevoNombreTemporal_CumpleElPatronYEsUnico()
        {
            var a = ScriptSql.NuevoNombreTemporal();
            var b = ScriptSql.NuevoNombreTemporal();

            Assert.True(ScriptSql.EsNombreTemporalValido(a), a);
            Assert.Matches("^ClinicaPrueba_[0-9a-f]{8}_tmp$", a);
            Assert.NotEqual(a, b);
        }

        [Theory]
        [InlineData("bdClinicaDental")]
        [InlineData("master")]
        [InlineData("ClinicaPrueba_tmp")]
        [InlineData("ClinicaPrueba_1234567_tmp")]        // 7 hex
        [InlineData("ClinicaPrueba_ABCDEF12_tmp")]       // mayúsculas
        [InlineData("ClinicaPrueba_12345678_tmp; DROP")] // inyección
        [InlineData("")]
        [InlineData(null)]
        public void EsNombreTemporalValido_RechazaNombresNoTemporales(string? nombre)
        {
            Assert.False(ScriptSql.EsNombreTemporalValido(nombre));
        }

        [Fact]
        public void DividirEnLotes_SeparaPorLineasGoComoSsms()
        {
            var script = "USE [x]\r\nGO\r\nCREATE TABLE t (a INT)\r\n  go  \r\n\r\nGO\r\nSELECT 'GO' AS texto -- GO en medio no separa\nGOTO etiqueta\nGO";

            var lotes = ScriptSql.DividirEnLotes(script);

            Assert.Equal(3, lotes.Count);
            Assert.Equal("USE [x]", lotes[0]);
            Assert.Equal("CREATE TABLE t (a INT)", lotes[1]);
            Assert.StartsWith("SELECT 'GO' AS texto", lotes[2]);
            Assert.Contains("GOTO etiqueta", lotes[2]);
        }

        [Fact]
        public void ApuntarABaseTemporal_ReemplazaElUse()
        {
            var resultado = ScriptSql.ApuntarABaseTemporal(
                "USE [bdClinicaDental]\nGO\n-- Ya aplicada en bdClinicaDental (comentario permitido)\nSELECT 1",
                "ClinicaPrueba_0123abcd_tmp");

            Assert.StartsWith("USE [ClinicaPrueba_0123abcd_tmp]", resultado);
            Assert.DoesNotContain("USE [bdClinicaDental]", resultado);
        }

        [Theory]
        [InlineData("SELECT * FROM [bdClinicaDental].[dbo].[Pacientes]")]
        [InlineData("SELECT * FROM bdClinicaDental.dbo.Pacientes")]
        [InlineData("SELECT * FROM bdClinicaDental..Pacientes")]
        public void ApuntarABaseTemporal_RechazaReferenciasEjecutablesALaBaseReal(string script)
        {
            Assert.Throws<InvalidOperationException>(() =>
                ScriptSql.ApuntarABaseTemporal(script, "ClinicaPrueba_0123abcd_tmp"));
        }

        [Fact]
        public void ApuntarABaseTemporal_RechazaNombreDeBaseNoTemporal()
        {
            Assert.Throws<ArgumentException>(() =>
                ScriptSql.ApuntarABaseTemporal("USE [bdClinicaDental]", "bdClinicaDental"));
        }
    }
}
