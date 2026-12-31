/*
    MIGRACIÓN 011: Las citas respetan los horarios y los bloqueos de los doctores
    - sp_validar_agenda_doctor (nuevo, lo usan los demás procedimientos): revisa si el doctor atiende
      de @p_inicio a @p_fin y devuelve en @p_resultado
            1  disponible
          -10  no atiende a esa hora: la cita completa (con su duración) debe caber dentro de una sola
               franja de HorariosDoctor de ese día; terminar justo al final de la franja se permite.
               Un doctor sin ninguna franja registrada atiende a cualquier hora
          -11  se cruza con un bloqueo del doctor
          -12  se cruza con un bloqueo de toda la clínica (se revisa primero)
      Con -11 y -12, @p_motivo_bloqueo trae el motivo. El de un bloqueo del doctor (-11) puede ser
      personal: la aplicación no se lo muestra al paciente.
      Las fechas de citas, horarios y bloqueos están en hora de Costa Rica (migración 006).
    - sp_guardar_cita, sp_actualizar_cita y sp_cambiar_estado_cita (al reactivar) agregan los códigos
      -10, -11 y -12 y el parámetro @p_motivo_bloqueo; el resto es igual que en la migración 007.
      Se revisa en los mismos casos que los traslapes: una cita que ya existía fuera del horario o en
      un bloqueo se puede editar si no cambian la fecha, la duración, el doctor ni el paciente.
      Los bloqueos se leen con HOLDLOCK: un bloqueo guardado al mismo tiempo espera a que termine la
      cita, y así aparece en la lista de citas afectadas.
    - sp_verificar_disponibilidad_doctor también revisa horarios y bloqueos.
    - sp_listar_citas_afectadas_bloqueo (nuevo): citas activas, que no han terminado, que se cruzan con
      un bloqueo ya guardado (de todos los doctores si es de toda la clínica). Solo informa: no cancela.
    - Las citas existentes no se modifican.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar de la 007 a la 010 y luego este script ANTES de publicar el código.
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Se crean vacíos si no existen y luego se alteran: el script es repetible sin CREATE OR ALTER
IF OBJECT_ID('dbo.sp_validar_agenda_doctor', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_validar_agenda_doctor] AS RETURN 0');
IF OBJECT_ID('dbo.sp_listar_citas_afectadas_bloqueo', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_listar_citas_afectadas_bloqueo] AS RETURN 0');
GO

/* ---------- 1. Horarios y bloqueos ---------- */
ALTER PROCEDURE [dbo].[sp_validar_agenda_doctor]
    @p_id_doctor INT,
    @p_inicio DATETIME,
    @p_fin DATETIME,
    @p_resultado INT OUTPUT,
    @p_motivo_bloqueo NVARCHAR(200) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_resultado = 1; -- Disponible
    SET @p_motivo_bloqueo = NULL;

    SELECT TOP 1 @p_resultado = -12, @p_motivo_bloqueo = motivo
    FROM dbo.BloqueosDoctor WITH (HOLDLOCK)
    WHERE id_doctor IS NULL AND fecha_hora_inicio < @p_fin AND fecha_hora_fin > @p_inicio
    ORDER BY fecha_hora_inicio;
    IF @p_resultado <> 1 RETURN;

    SELECT TOP 1 @p_resultado = -11, @p_motivo_bloqueo = motivo
    FROM dbo.BloqueosDoctor WITH (HOLDLOCK)
    WHERE id_doctor = @p_id_doctor AND fecha_hora_inicio < @p_fin AND fecha_hora_fin > @p_inicio
    ORDER BY fecha_hora_inicio;
    IF @p_resultado <> 1 RETURN;

    -- dia_semana: 0 = domingo (7/1/1900 fue domingo); no depende de SET DATEFIRST
    IF EXISTS (SELECT 1 FROM dbo.HorariosDoctor WHERE id_doctor = @p_id_doctor)
       AND NOT EXISTS (
            SELECT 1 FROM dbo.HorariosDoctor
            WHERE id_doctor = @p_id_doctor
              AND dia_semana = DATEDIFF(DAY, '19000107', @p_inicio) % 7
              AND CAST(@p_inicio AS DATE) = CAST(@p_fin AS DATE)
              AND hora_inicio <= CAST(@p_inicio AS TIME)
              AND hora_fin >= CAST(@p_fin AS TIME))
        SET @p_resultado = -10; -- Fuera del horario del doctor
END
GO

/* ---------- 2. Citas ---------- */
ALTER PROCEDURE [dbo].[sp_guardar_cita]
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_motivo TEXT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_duracion_minutos INT = NULL,
    @p_id_cita INT = NULL OUTPUT,
    @p_motivo_bloqueo NVARCHAR(200) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
    SET @p_motivo_bloqueo = NULL;
    SET @p_id_cita = NULL;

    DECLARE @duracion INT = ISNULL(@p_duracion_minutos, 30);
    DECLARE @ahora DATETIME = dbo.fn_ahora_costa_rica();
    DECLARE @minuto_actual DATETIME = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, @ahora), 0);
    DECLARE @fin DATETIME;

    IF @duracion NOT BETWEEN 15 AND 240
    BEGIN
        SET @p_respuesta = -5; -- Duración inválida
        RETURN;
    END

    IF @p_fecha_hora < @minuto_actual
    BEGIN
        SET @p_respuesta = -3; -- Fecha en el pasado
        RETURN;
    END

    SET @fin = DATEADD(MINUTE, @duracion, @p_fecha_hora);
    DECLARE @agenda INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Pacientes WHERE id_paciente = @p_id_paciente AND activo = 1)
           OR NOT EXISTS (SELECT 1 FROM dbo.Doctores WHERE id_doctor = @p_id_doctor AND activo = 1)
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Paciente o doctor no existen o no están activos
            RETURN;
        END

        IF ISNULL(@p_estado, 'programada') NOT IN ('cancelada', 'completada')
        BEGIN
            -- Horario y bloqueos del doctor (y de toda la clínica)
            EXEC dbo.sp_validar_agenda_doctor @p_id_doctor, @p_fecha_hora, @fin, @agenda OUTPUT, @p_motivo_bloqueo OUTPUT;
            IF @agenda <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = @agenda; -- -10 fuera de horario, -11 bloqueo del doctor, -12 de la clínica
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
                WHERE id_doctor = @p_id_doctor
                  AND fecha_hora < @fin
                  AND fecha_hora > DATEADD(MINUTE, -240, @p_fecha_hora)
                  AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @p_fecha_hora
                  AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = 0; -- Traslape con otra cita del doctor
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
                WHERE id_paciente = @p_id_paciente
                  AND fecha_hora < @fin
                  AND fecha_hora > DATEADD(MINUTE, -240, @p_fecha_hora)
                  AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @p_fecha_hora
                  AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = -4; -- Traslape con otra cita del paciente
                RETURN;
            END
        END

        INSERT INTO dbo.Citas (id_paciente, id_doctor, fecha_hora, motivo, estado, duracion_minutos)
        VALUES (@p_id_paciente, @p_id_doctor, @p_fecha_hora, @p_motivo, @p_estado, @duracion);

        SET @p_id_cita = SCOPE_IDENTITY();
        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1;
        SET @p_id_cita = NULL;
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

ALTER PROCEDURE [dbo].[sp_actualizar_cita]
    @p_cita_id INT,
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_motivo TEXT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_duracion_minutos INT = NULL,
    @p_motivo_bloqueo NVARCHAR(200) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
    SET @p_motivo_bloqueo = NULL;

    DECLARE @ahora DATETIME = dbo.fn_ahora_costa_rica();
    DECLARE @minuto_actual DATETIME = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, @ahora), 0);
    DECLARE @fecha_actual DATETIME, @duracion_actual INT, @paciente_actual INT, @doctor_actual INT,
            @estado_actual VARCHAR(20), @duracion INT, @fin DATETIME;
    DECLARE @agenda INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @fecha_actual = fecha_hora, @duracion_actual = duracion_minutos,
               @paciente_actual = id_paciente, @doctor_actual = id_doctor, @estado_actual = estado
        FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
        WHERE id_cita = @p_cita_id;

        IF @fecha_actual IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Cita no encontrada
            RETURN;
        END

        SET @duracion = ISNULL(@p_duracion_minutos, @duracion_actual);
        IF @duracion NOT BETWEEN 15 AND 240
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -6; -- Duración inválida
            RETURN;
        END

        -- Una cita vieja se puede editar; lo que no se permite es moverla a una fecha pasada
        IF @p_fecha_hora <> @fecha_actual AND @p_fecha_hora < @minuto_actual
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -5; -- Nueva fecha en el pasado
            RETURN;
        END

        -- Paciente y doctor deben existir; si se cambian, el nuevo debe estar activo
        IF NOT EXISTS (SELECT 1 FROM dbo.Pacientes WHERE id_paciente = @p_id_paciente
                       AND (activo = 1 OR @p_id_paciente = @paciente_actual))
           OR NOT EXISTS (SELECT 1 FROM dbo.Doctores WHERE id_doctor = @p_id_doctor
                          AND (activo = 1 OR @p_id_doctor = @doctor_actual))
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -3; -- Paciente o doctor no existen o no están activos
            RETURN;
        END

        SET @fin = DATEADD(MINUTE, @duracion, @p_fecha_hora);

        IF ISNULL(@p_estado, 'programada') NOT IN ('cancelada', 'completada')
           AND (@p_fecha_hora <> @fecha_actual OR @duracion <> @duracion_actual
                OR @p_id_doctor <> @doctor_actual OR @p_id_paciente <> @paciente_actual
                OR ISNULL(@estado_actual, 'programada') IN ('cancelada', 'completada'))
        BEGIN
            -- Horario y bloqueos del doctor (y de toda la clínica)
            EXEC dbo.sp_validar_agenda_doctor @p_id_doctor, @p_fecha_hora, @fin, @agenda OUTPUT, @p_motivo_bloqueo OUTPUT;
            IF @agenda <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = @agenda; -- -10 fuera de horario, -11 bloqueo del doctor, -12 de la clínica
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
                WHERE id_doctor = @p_id_doctor
                  AND id_cita <> @p_cita_id
                  AND fecha_hora < @fin
                  AND fecha_hora > DATEADD(MINUTE, -240, @p_fecha_hora)
                  AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @p_fecha_hora
                  AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = 0; -- Traslape con otra cita del doctor
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
                WHERE id_paciente = @p_id_paciente
                  AND id_cita <> @p_cita_id
                  AND fecha_hora < @fin
                  AND fecha_hora > DATEADD(MINUTE, -240, @p_fecha_hora)
                  AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @p_fecha_hora
                  AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = -4; -- Traslape con otra cita del paciente
                RETURN;
            END
        END

        UPDATE dbo.Citas
        SET id_paciente = @p_id_paciente,
            id_doctor = @p_id_doctor,
            fecha_hora = @p_fecha_hora,
            motivo = @p_motivo,
            estado = @p_estado,
            duracion_minutos = @duracion
        WHERE id_cita = @p_cita_id;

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

ALTER PROCEDURE [dbo].[sp_cambiar_estado_cita]
    @p_cita_id INT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_motivo_bloqueo NVARCHAR(200) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
    SET @p_motivo_bloqueo = NULL;

    DECLARE @fecha DATETIME, @fin DATETIME, @paciente INT, @doctor INT, @estado_actual VARCHAR(20);
    DECLARE @agenda INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @fecha = fecha_hora, @fin = DATEADD(MINUTE, duracion_minutos, fecha_hora),
               @paciente = id_paciente, @doctor = id_doctor, @estado_actual = estado
        FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
        WHERE id_cita = @p_cita_id;

        IF @fecha IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SET @p_respuesta = -2; -- Cita no encontrada
            RETURN;
        END

        -- Reactivar una cita cancelada o completada vuelve a ocupar su horario
        IF ISNULL(@p_estado, 'programada') NOT IN ('cancelada', 'completada')
           AND ISNULL(@estado_actual, 'programada') IN ('cancelada', 'completada')
        BEGIN
            -- Horario y bloqueos del doctor (y de toda la clínica)
            EXEC dbo.sp_validar_agenda_doctor @doctor, @fecha, @fin, @agenda OUTPUT, @p_motivo_bloqueo OUTPUT;
            IF @agenda <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = @agenda; -- -10 fuera de horario, -11 bloqueo del doctor, -12 de la clínica
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
                WHERE id_doctor = @doctor
                  AND id_cita <> @p_cita_id
                  AND fecha_hora < @fin
                  AND fecha_hora > DATEADD(MINUTE, -240, @fecha)
                  AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @fecha
                  AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = 0; -- Traslape con otra cita del doctor
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM dbo.Citas WITH (UPDLOCK, HOLDLOCK)
                WHERE id_paciente = @paciente
                  AND id_cita <> @p_cita_id
                  AND fecha_hora < @fin
                  AND fecha_hora > DATEADD(MINUTE, -240, @fecha)
                  AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @fecha
                  AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = -4; -- Traslape con otra cita del paciente
                RETURN;
            END
        END

        UPDATE dbo.Citas SET estado = @p_estado WHERE id_cita = @p_cita_id;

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

-- Solo lectura: el doctor atiende a esa hora y ninguna cita activa suya se traslapa
ALTER PROCEDURE [dbo].[sp_verificar_disponibilidad_doctor]
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_cita_id INT = NULL,  -- Para excluir la cita actual en actualizaciones
    @p_disponible BIT OUTPUT,
    @p_duracion_minutos INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @fin DATETIME = DATEADD(MINUTE, ISNULL(@p_duracion_minutos, 30), @p_fecha_hora);
    DECLARE @agenda INT;

    EXEC dbo.sp_validar_agenda_doctor @p_id_doctor, @p_fecha_hora, @fin, @agenda OUTPUT;

    IF @agenda <> 1 OR EXISTS (
        SELECT 1 FROM dbo.Citas
        WHERE id_doctor = @p_id_doctor
          AND (@p_cita_id IS NULL OR id_cita <> @p_cita_id)
          AND fecha_hora < @fin
          AND fecha_hora > DATEADD(MINUTE, -240, @p_fecha_hora)
          AND DATEADD(MINUTE, duracion_minutos, fecha_hora) > @p_fecha_hora
          AND ISNULL(estado, 'programada') NOT IN ('cancelada', 'completada'))
        SET @p_disponible = 0; -- No disponible
    ELSE
        SET @p_disponible = 1; -- Disponible
END
GO

/* ---------- 3. Citas afectadas por un bloqueo ---------- */
ALTER PROCEDURE [dbo].[sp_listar_citas_afectadas_bloqueo]
    @p_id_bloqueo INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
        c.duracion_minutos,
        c.estado AS estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre
    FROM dbo.BloqueosDoctor b
    INNER JOIN dbo.Citas c ON c.fecha_hora < b.fecha_hora_fin
        AND DATEADD(MINUTE, c.duracion_minutos, c.fecha_hora) > b.fecha_hora_inicio
        AND (b.id_doctor IS NULL OR c.id_doctor = b.id_doctor)
    INNER JOIN dbo.Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN dbo.Doctores d ON c.id_doctor = d.id_doctor
    WHERE b.id_bloqueo = @p_id_bloqueo
      AND ISNULL(c.estado, 'programada') NOT IN ('cancelada', 'completada')
      AND DATEADD(MINUTE, c.duracion_minutos, c.fecha_hora) > dbo.fn_ahora_costa_rica()
    ORDER BY c.fecha_hora, d.nombre;
END
GO
