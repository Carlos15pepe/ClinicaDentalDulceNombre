/*
    MIGRACIÓN 009: Procedimientos de los horarios de los doctores (tabla HorariosDoctor, migración 008)
    - Dos franjas del mismo doctor y el mismo día se traslapan si una empieza antes de que termine la otra:
          inicio_A < fin_B  y  inicio_B < fin_A
      Las franjas que solo se tocan se permiten (8:00-12:00 y 12:00-13:00).
      El guardado bloquea la fila del doctor (UPDLOCK + HOLDLOCK): dos guardados simultáneos del
      mismo doctor se hacen uno después del otro y no pueden crear un traslape.
    - Procedimientos (estándar de la migración 003: @p_mensaje_error; no mostrarlo al usuario):
        sp_listar_horarios_doctor     franjas de un doctor, de lunes a domingo y por hora de inicio
        sp_guardar_horario_doctor     1 creada (id en @p_id_horario), 0 traslape con otra franja, -1 error,
                                      -2 doctor inexistente o inactivo, -3 día u horas inválidos
        sp_eliminar_horario_doctor    1 eliminada (sus datos en los parámetros OUTPUT, para la bitácora),
                                      -1 error, -2 franja no encontrada
      Los mensajes para el usuario están en C# (ResultadoHorarioMensajes).
      La bitácora (BitacoraMovimientos) la escribe el repositorio, como en las demás tablas.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar la 008 y luego este script ANTES de publicar el código.
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Se crean vacíos si no existen y luego se alteran: el script es repetible sin CREATE OR ALTER
IF OBJECT_ID('dbo.sp_listar_horarios_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_listar_horarios_doctor] AS RETURN 0');
IF OBJECT_ID('dbo.sp_guardar_horario_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_guardar_horario_doctor] AS RETURN 0');
IF OBJECT_ID('dbo.sp_eliminar_horario_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_eliminar_horario_doctor] AS RETURN 0');
GO

/* ---------- 1. Listar ---------- */
ALTER PROCEDURE [dbo].[sp_listar_horarios_doctor]
    @p_id_doctor INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_horario, id_doctor, dia_semana, hora_inicio, hora_fin
    FROM dbo.HorariosDoctor
    WHERE id_doctor = @p_id_doctor
    ORDER BY (dia_semana + 6) % 7, hora_inicio; -- lunes primero, domingo al final
END
GO

/* ---------- 2. Guardar ---------- */
ALTER PROCEDURE [dbo].[sp_guardar_horario_doctor]
    @p_id_doctor INT,
    @p_dia_semana TINYINT,
    @p_hora_inicio TIME(0),
    @p_hora_fin TIME(0),
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_id_horario INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
    SET @p_id_horario = NULL;

    IF @p_dia_semana IS NULL OR @p_dia_semana > 6
       OR @p_hora_inicio IS NULL OR @p_hora_fin IS NULL OR @p_hora_fin <= @p_hora_inicio
    BEGIN
        SET @p_respuesta = -3; -- Día u horas inválidos
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        -- El bloqueo de la fila del doctor pone en fila los guardados simultáneos de sus horarios
        IF NOT EXISTS (SELECT 1 FROM dbo.Doctores WITH (UPDLOCK, HOLDLOCK)
                       WHERE id_doctor = @p_id_doctor AND activo = 1)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Doctor inexistente o inactivo
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.HorariosDoctor
                   WHERE id_doctor = @p_id_doctor
                     AND dia_semana = @p_dia_semana
                     AND hora_inicio < @p_hora_fin
                     AND hora_fin > @p_hora_inicio)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = 0; -- Traslape con otra franja del mismo día
            RETURN;
        END

        INSERT INTO dbo.HorariosDoctor (id_doctor, dia_semana, hora_inicio, hora_fin)
        VALUES (@p_id_doctor, @p_dia_semana, @p_hora_inicio, @p_hora_fin);

        SET @p_id_horario = SCOPE_IDENTITY();
        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1;
        SET @p_id_horario = NULL;
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

/* ---------- 3. Eliminar ---------- */
ALTER PROCEDURE [dbo].[sp_eliminar_horario_doctor]
    @p_id_horario INT,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_id_doctor INT = NULL OUTPUT,
    @p_dia_semana TINYINT = NULL OUTPUT,
    @p_hora_inicio TIME(0) = NULL OUTPUT,
    @p_hora_fin TIME(0) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    DECLARE @eliminada TABLE (id_doctor INT, dia_semana TINYINT, hora_inicio TIME(0), hora_fin TIME(0));

    BEGIN TRY
        BEGIN TRANSACTION;

        DELETE FROM dbo.HorariosDoctor
        OUTPUT deleted.id_doctor, deleted.dia_semana, deleted.hora_inicio, deleted.hora_fin INTO @eliminada
        WHERE id_horario = @p_id_horario;

        IF NOT EXISTS (SELECT 1 FROM @eliminada)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Franja no encontrada
            RETURN;
        END

        SELECT @p_id_doctor = id_doctor, @p_dia_semana = dia_semana,
               @p_hora_inicio = hora_inicio, @p_hora_fin = hora_fin
        FROM @eliminada;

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
