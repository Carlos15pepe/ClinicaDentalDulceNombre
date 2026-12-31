/*
    MIGRACIÓN 010: Procedimientos de los bloqueos de los doctores (tabla BloqueosDoctor, migración 008)
    - Un bloqueo es un período sin atención: vacaciones, almuerzo, capacitación o feriado.
      id_doctor NULL = toda la clínica. Fechas en hora de Costa Rica (migración 006); el fin no se incluye.
    - Dos bloqueos se traslapan si uno empieza antes de que termine el otro:
          inicio_A < fin_B  y  inicio_B < fin_A
      Los que solo se tocan se permiten. Se compara con los bloqueos del mismo doctor, o con los de
      toda la clínica si el nuevo es de toda la clínica. Un bloqueo de un doctor sí puede coincidir con
      uno de toda la clínica (por ejemplo, unas vacaciones que incluyen un feriado).
      Los guardados simultáneos se hacen uno después del otro: se bloquea la fila del doctor
      (UPDLOCK + HOLDLOCK) o, si es de toda la clínica, un bloqueo de aplicación (sp_getapplock).
    - Procedimientos (estándar de la migración 003: @p_mensaje_error; no mostrarlo al usuario):
        sp_listar_bloqueos_doctor     bloqueos del doctor y de toda la clínica (@p_id_doctor NULL = solo los de
                                      la clínica): primero los vigentes y futuros, del más próximo al más
                                      lejano; al final los finalizados, del más reciente al más antiguo
        sp_guardar_bloqueo_doctor     1 creado (id en @p_id_bloqueo), 0 traslape con otro bloqueo, -1 error,
                                      -2 doctor inexistente o inactivo, -3 fechas inválidas, -4 motivo vacío
        sp_eliminar_bloqueo_doctor    1 eliminado (sus datos en los parámetros OUTPUT, para la bitácora),
                                      -1 error, -2 bloqueo no encontrado
      Los permisos (quién puede crear o eliminar) los valida la aplicación.
      Los mensajes para el usuario están en C# (ResultadoBloqueoMensajes).
      La bitácora (BitacoraMovimientos) la escribe el repositorio, como en las demás tablas.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar la 008, la 009 y luego este script ANTES de publicar el código.
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Se crean vacíos si no existen y luego se alteran: el script es repetible sin CREATE OR ALTER
IF OBJECT_ID('dbo.sp_listar_bloqueos_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_listar_bloqueos_doctor] AS RETURN 0');
IF OBJECT_ID('dbo.sp_guardar_bloqueo_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_guardar_bloqueo_doctor] AS RETURN 0');
IF OBJECT_ID('dbo.sp_eliminar_bloqueo_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_eliminar_bloqueo_doctor] AS RETURN 0');
GO

/* ---------- 1. Listar ---------- */
ALTER PROCEDURE [dbo].[sp_listar_bloqueos_doctor]
    @p_id_doctor INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @ahora DATETIME = dbo.fn_ahora_costa_rica();

    SELECT b.id_bloqueo, b.id_doctor, b.fecha_hora_inicio, b.fecha_hora_fin, b.motivo, f.finalizado
    FROM dbo.BloqueosDoctor b
    CROSS APPLY (SELECT CAST(CASE WHEN b.fecha_hora_fin <= @ahora THEN 1 ELSE 0 END AS BIT) AS finalizado) f
    WHERE b.id_doctor = @p_id_doctor OR b.id_doctor IS NULL
    ORDER BY f.finalizado,
             CASE WHEN f.finalizado = 0 THEN b.fecha_hora_inicio END,
             b.fecha_hora_inicio DESC,
             b.id_bloqueo;
END
GO

/* ---------- 2. Guardar ---------- */
ALTER PROCEDURE [dbo].[sp_guardar_bloqueo_doctor]
    @p_id_doctor INT, -- NULL = toda la clínica
    @p_fecha_hora_inicio DATETIME,
    @p_fecha_hora_fin DATETIME,
    @p_motivo NVARCHAR(200),
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_id_bloqueo INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
    SET @p_id_bloqueo = NULL;
    SET @p_motivo = LTRIM(RTRIM(@p_motivo));

    DECLARE @candado INT;

    IF @p_fecha_hora_inicio IS NULL OR @p_fecha_hora_fin IS NULL OR @p_fecha_hora_fin <= @p_fecha_hora_inicio
    BEGIN
        SET @p_respuesta = -3; -- Fechas inválidas
        RETURN;
    END

    IF ISNULL(@p_motivo, N'') = N''
    BEGIN
        SET @p_respuesta = -4; -- Motivo vacío
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @p_id_doctor IS NULL
        BEGIN
            -- Sin fila de doctor que bloquear; se libera al terminar la transacción
            EXEC @candado = sp_getapplock @Resource = N'BloqueosDoctor_clinica', @LockMode = 'Exclusive';
            IF @candado < 0
                RAISERROR(N'No se obtuvo el bloqueo de aplicación BloqueosDoctor_clinica (%d)', 16, 1, @candado);
        END
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Doctores WITH (UPDLOCK, HOLDLOCK)
                            WHERE id_doctor = @p_id_doctor AND activo = 1)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Doctor inexistente o inactivo
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.BloqueosDoctor
                   WHERE (id_doctor = @p_id_doctor OR (id_doctor IS NULL AND @p_id_doctor IS NULL))
                     AND fecha_hora_inicio < @p_fecha_hora_fin
                     AND fecha_hora_fin > @p_fecha_hora_inicio)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = 0; -- Traslape con otro bloqueo
            RETURN;
        END

        INSERT INTO dbo.BloqueosDoctor (id_doctor, fecha_hora_inicio, fecha_hora_fin, motivo)
        VALUES (@p_id_doctor, @p_fecha_hora_inicio, @p_fecha_hora_fin, @p_motivo);

        SET @p_id_bloqueo = SCOPE_IDENTITY();
        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1;
        SET @p_id_bloqueo = NULL;
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

/* ---------- 3. Eliminar ---------- */
ALTER PROCEDURE [dbo].[sp_eliminar_bloqueo_doctor]
    @p_id_bloqueo INT,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_id_doctor INT = NULL OUTPUT,
    @p_fecha_hora_inicio DATETIME = NULL OUTPUT,
    @p_fecha_hora_fin DATETIME = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    DECLARE @eliminado TABLE (id_doctor INT NULL, fecha_hora_inicio DATETIME, fecha_hora_fin DATETIME);

    BEGIN TRY
        BEGIN TRANSACTION;

        DELETE FROM dbo.BloqueosDoctor
        OUTPUT deleted.id_doctor, deleted.fecha_hora_inicio, deleted.fecha_hora_fin INTO @eliminado
        WHERE id_bloqueo = @p_id_bloqueo;

        IF NOT EXISTS (SELECT 1 FROM @eliminado)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Bloqueo no encontrado
            RETURN;
        END

        SELECT @p_id_doctor = id_doctor, @p_fecha_hora_inicio = fecha_hora_inicio, @p_fecha_hora_fin = fecha_hora_fin
        FROM @eliminado;

        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1;
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO
