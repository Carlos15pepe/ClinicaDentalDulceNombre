/*
    DEMOSTRACIÓN: odontograma de ejemplo
    NO es una migración: no va en Database/migraciones/ ni se aplica en producción.
    Sirve para ver las pantallas de solo lectura (fase 4) antes de que exista el editor (fase 5).

    Requisitos: migración 004 aplicada.

    Qué hace:
      1. Toma el diagnóstico @id_diagnostico. Si se deja en NULL, usa el diagnóstico más reciente
         que todavía no tenga odontograma.
      2. Llama a sp_guardar_odontograma (mismas reglas que la aplicación) con una dentición
         permanente y hallazgos de ejemplo en rojo (por tratar) y azul (tratado/existente).
      3. Escribe el movimiento en BitacoraMovimientos, como lo hace la aplicación.
      4. Muestra las rutas para verlo en la aplicación.
    Todo ocurre en una transacción.

    Por defecto es un ENSAYO (@solo_simular = 1): hace todo, muestra el resultado y deshace los
    cambios con ROLLBACK. Para guardarlo de verdad, cambiar a @solo_simular = 0 y ejecutar otra vez.

    Para borrar el odontograma de demostración después (las marcas se borran en cascada):
        DELETE FROM dbo.Odontogramas WHERE id_odontograma = <id que mostró el script>;
*/
USE [bdClinicaDental]
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @solo_simular   BIT = 1;      -- 1 = ensayo (ROLLBACK), 0 = guardar
DECLARE @id_diagnostico INT = NULL;   -- NULL = el más reciente sin odontograma

DECLARE @id_paciente INT, @id_odontograma INT, @respuesta INT, @mensaje_error NVARCHAR(4000);
DECLARE @marcas dbo.TipoOdontogramaDetalle;

IF OBJECT_ID('dbo.sp_guardar_odontograma', 'P') IS NULL
BEGIN
    RAISERROR(N'Falta la migración 004 (sp_guardar_odontograma no existe).', 16, 1);
    RETURN;
END

IF @id_diagnostico IS NULL
    SELECT TOP (1) @id_diagnostico = d.id_diagnostico
    FROM dbo.Diagnosticos d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Odontogramas o WHERE o.id_diagnostico = d.id_diagnostico)
    ORDER BY d.fecha_diagnostico DESC, d.id_diagnostico DESC;

SELECT @id_paciente = id_paciente FROM dbo.Diagnosticos WHERE id_diagnostico = @id_diagnostico;

IF @id_paciente IS NULL
BEGIN
    RAISERROR(N'No hay un diagnóstico disponible (o @id_diagnostico no existe).', 16, 1);
    RETURN;
END

-- Hallazgos de ejemplo (cara NULL = diente completo; situación P = por tratar, T = tratado/existente)
INSERT INTO @marcas (numero_diente, cara, codigo_estado, situacion, nota) VALUES
    (16, 'O',  'CARIES',              'P', N'Caries oclusal profunda'),
    (16, 'M',  'OBTURACION',          'T', NULL),
    (17, 'O',  'SELLANTE',            'T', NULL),
    (11, 'O',  'FRACTURA',            'P', N'Borde incisal'),
    (21, NULL, 'CORONA',              'T', NULL),
    (21, NULL, 'ENDODONCIA',          'T', NULL),
    (26, 'L',  'CARIES',              'P', NULL),
    (36, NULL, 'EXTRACCION_INDICADA', 'P', NULL),
    (46, 'O',  'OBTURACION',          'P', N'Cambiar obturación'),
    (46, 'V',  'CARIES',              'P', NULL),
    (38, NULL, 'AUSENTE',             'T', NULL),
    (48, NULL, 'AUSENTE',             'T', NULL),
    (45, NULL, 'IMPLANTE',            'T', NULL);

BEGIN TRANSACTION;

EXEC dbo.sp_guardar_odontograma
    @p_id_diagnostico = @id_diagnostico,
    @p_denticion      = 'P',
    @p_observaciones  = N'Odontograma de demostración. Control en 6 meses.',
    @p_detalle        = @marcas,
    @p_id_odontograma = @id_odontograma OUTPUT,
    @p_respuesta      = @respuesta OUTPUT,
    @p_mensaje_error  = @mensaje_error OUTPUT;

IF @respuesta NOT IN (1, 2)
BEGIN
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT N'No se guardó. Respuesta de sp_guardar_odontograma: ' + CAST(@respuesta AS NVARCHAR(10))
        + N' (-2 diagnóstico no existe, -3 plazo de 24 horas vencido, -4 datos inválidos, -1 error).';
    IF @mensaje_error IS NOT NULL PRINT @mensaje_error;
    RETURN;
END

INSERT INTO dbo.BitacoraMovimientos (fecha_movimiento, tipoOperacion, nombre_tabla, id_registro_afectado, detalle)
VALUES (GETDATE(), CASE @respuesta WHEN 1 THEN 'INSERT' ELSE 'UPDATE' END, 'Odontogramas', @id_odontograma,
        'Odontograma ' + CAST(@id_odontograma AS VARCHAR(10)) + ' de demostración para el diagnóstico '
        + CAST(@id_diagnostico AS VARCHAR(10)) + '. Guardado por: script Database/demo/demo_odontograma.sql.');

-- Resultado
SELECT o.id_odontograma, o.id_diagnostico, d.id_paciente, p.nombre AS paciente, d.id_cita,
       (SELECT COUNT(*) FROM dbo.OdontogramaDetalle od WHERE od.id_odontograma = o.id_odontograma) AS marcas
FROM dbo.Odontogramas o
JOIN dbo.Diagnosticos d ON d.id_diagnostico = o.id_diagnostico
JOIN dbo.Pacientes p    ON p.id_paciente = d.id_paciente
WHERE o.id_odontograma = @id_odontograma;

IF @solo_simular = 1
BEGIN
    ROLLBACK TRANSACTION;
    PRINT N'ENSAYO: no se guardó nada. Cambie @solo_simular a 0 para guardar el odontograma de demostración.';
END
ELSE
BEGIN
    COMMIT TRANSACTION;
    PRINT N'Odontograma de demostración guardado (id ' + CAST(@id_odontograma AS NVARCHAR(10)) + N').';
    PRINT N'Como Doctor:   /OdontogramaADO/Ver/' + CAST(@id_odontograma AS NVARCHAR(10));
    PRINT N'               /OdontogramaADO/Historial/' + CAST(@id_paciente AS NVARCHAR(10));
    PRINT N'Como Paciente (id ' + CAST(@id_paciente AS NVARCHAR(10)) + N'): /OdontogramaADO/MisOdontogramas';
END
GO
