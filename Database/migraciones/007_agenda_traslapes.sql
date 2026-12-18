/*
    MIGRACIÓN 007: Agenda sin traslapes ni citas en el pasado
    - Citas.duracion_minutos INT NOT NULL, 30 por defecto (las citas existentes quedan en 30),
      entre 15 y 240 minutos (CK_Citas_duracion_minutos). El formulario ofrece 15/30/45/60/90/120.
    - Índices IX_Citas_doctor_fecha e IX_Citas_paciente_fecha para buscar traslapes.
    - Dos citas se traslapan si una empieza antes de que termine la otra:
          inicio_A < fin_B  y  inicio_B < fin_A        (fin = fecha_hora + duracion_minutos)
      Una cita que termina justo cuando empieza otra no se traslapa (9:00-9:30 y 9:30-10:00).
      Solo cuentan las citas activas: las canceladas y las completadas no ocupan el horario
      (estado NULL cuenta como 'programada', el valor por defecto).
      Se valida para el doctor y también para el paciente, aunque sea con otro doctor.
      La búsqueda usa UPDLOCK + HOLDLOCK: dos guardados simultáneos no pueden crear un traslape.
    - No se pueden crear citas en el pasado (hora de Costa Rica, dbo.fn_ahora_costa_rica() de la
      migración 006; se acepta el minuto actual porque el formulario no tiene segundos).
      Al editar, una cita vieja se puede modificar (por ejemplo su estado); solo se rechaza
      moverla a otra fecha en el pasado. Si no cambian el horario, el doctor, el paciente ni se
      reactiva la cita, no se revisan traslapes (marcar como completada una cita vieja no falla).
    - Procedimientos (estándar de la migración 003: @p_mensaje_error; no mostrarlo al usuario):
        sp_guardar_cita            1 creada (id en @p_id_cita), 0 traslape del doctor, -1 error,
                                   -2 paciente o doctor inexistente o inactivo, -3 fecha en el pasado,
                                   -4 traslape del paciente, -5 duración inválida
        sp_actualizar_cita         1 actualizada, 0 traslape del doctor, -1 error, -2 cita no encontrada,
                                   -3 paciente o doctor inexistente (o inactivo si se cambia),
                                   -4 traslape del paciente, -5 nueva fecha en el pasado, -6 duración inválida
                                   @p_duracion_minutos NULL = conservar la duración actual
        sp_cambiar_estado_cita     1 ok, 0 traslape del doctor, -1 error, -2 cita no encontrada,
                                   -4 traslape del paciente (al reactivar una cita cancelada o completada)
        sp_verificar_disponibilidad_doctor   con @p_duracion_minutos (NULL = 30)
        sp_listar_citas, sp_obtener_cita_por_id, sp_obtener_citas_por_doctor,
        sp_obtener_citas_por_paciente, sp_obtener_citas_por_estado,
        sp_obtener_citas_por_rango_fechas    devuelven duracion_minutos
      Los parámetros nuevos tienen valor por defecto: el código anterior sigue funcionando.
    - Los datos existentes no se modifican: si ya hay citas traslapadas, quedan como están.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar la 006 y luego este script ANTES de publicar el código.
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* ---------- 1. Duración e índices ---------- */
IF COL_LENGTH('dbo.Citas', 'duracion_minutos') IS NULL
    ALTER TABLE dbo.Citas ADD duracion_minutos INT NOT NULL
        CONSTRAINT DF_Citas_duracion_minutos DEFAULT (30);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Citas_duracion_minutos')
    ALTER TABLE dbo.Citas WITH CHECK ADD CONSTRAINT CK_Citas_duracion_minutos
        CHECK (duracion_minutos BETWEEN 15 AND 240);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Citas_doctor_fecha' AND object_id = OBJECT_ID('dbo.Citas'))
    CREATE INDEX IX_Citas_doctor_fecha ON dbo.Citas (id_doctor, fecha_hora) INCLUDE (duracion_minutos, estado);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Citas_paciente_fecha' AND object_id = OBJECT_ID('dbo.Citas'))
    CREATE INDEX IX_Citas_paciente_fecha ON dbo.Citas (id_paciente, fecha_hora) INCLUDE (duracion_minutos, estado);
GO

/* ---------- 2. Escritura ---------- */
ALTER PROCEDURE [dbo].[sp_guardar_cita]
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_motivo TEXT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT,
    @p_duracion_minutos INT = NULL,
    @p_id_cita INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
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
    @p_duracion_minutos INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    DECLARE @ahora DATETIME = dbo.fn_ahora_costa_rica();
    DECLARE @minuto_actual DATETIME = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, @ahora), 0);
    DECLARE @fecha_actual DATETIME, @duracion_actual INT, @paciente_actual INT, @doctor_actual INT,
            @estado_actual VARCHAR(20), @duracion INT, @fin DATETIME;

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
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    DECLARE @fecha DATETIME, @fin DATETIME, @paciente INT, @doctor INT, @estado_actual VARCHAR(20);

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

-- Solo lectura: el doctor está libre si ninguna cita activa suya se traslapa con el horario dado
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

    IF EXISTS (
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

/* ---------- 3. Lectura: mismas consultas, con duracion_minutos ---------- */
ALTER PROCEDURE [dbo].[sp_listar_citas]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
        c.duracion_minutos,
        c.motivo AS motivo,
        c.estado AS estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    ORDER BY c.fecha_hora DESC;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_cita_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
        c.duracion_minutos,
        c.motivo AS motivo,
        c.estado AS estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    WHERE c.id_cita = @Id;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_citas_por_doctor]
    @p_doctor_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora,
        c.duracion_minutos,
        c.motivo,
        c.estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    WHERE c.id_doctor = @p_doctor_id
    ORDER BY c.fecha_hora DESC;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_citas_por_paciente]
    @p_paciente_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora,
        c.duracion_minutos,
        c.motivo,
        c.estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    WHERE c.id_paciente = @p_paciente_id
    ORDER BY c.fecha_hora DESC;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_citas_por_estado]
    @p_estado VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
        c.duracion_minutos,
        c.motivo AS motivo,
        c.estado AS estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    WHERE c.estado = @p_estado
    ORDER BY c.fecha_hora DESC;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_citas_por_rango_fechas]
    @p_fecha_inicio DATE,
    @p_fecha_fin DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
        c.duracion_minutos,
        c.motivo AS motivo,
        c.estado AS estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    WHERE CAST(c.fecha_hora AS DATE) BETWEEN @p_fecha_inicio AND @p_fecha_fin
    ORDER BY c.fecha_hora DESC;
END
GO
