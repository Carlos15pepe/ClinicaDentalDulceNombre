/*
    MIGRACIÓN 006: Hora de Costa Rica independiente del servidor (tarea 1.4)
    - dbo.fn_ahora_costa_rica(): fecha y hora actual de Costa Rica (UTC-6, sin horario de verano)
      como DATETIME, calculada desde SYSDATETIMEOFFSET() con AT TIME ZONE. Reemplaza a GETDATE(),
      que devuelve la hora del servidor (UTC en Azure SQL y en la mayoría de los servidores en la nube).
      Requiere SQL Server 2016 o posterior (AT TIME ZONE); Azure SQL lo soporta.
    - Valores por defecto con la función (se reemplazan los DEFAULT (getdate()) de la línea base):
        AyudaFAQ.fecha_creacion, BitacoraMovimientos.fecha_movimiento, ContactoSoporte.fecha_contacto,
        Diagnosticos.fecha_diagnostico, RecuperacionPassword.fecha_creacion, VersionInfo.fecha_creacion,
        Odontogramas.fecha_registro
      Quedan con nombre fijo DF_<tabla>_<columna>.
    - Procedimientos que usaban GETDATE():
        sp_guardar_diagnostico, sp_actualizar_diagnostico, sp_guardar_contacto_soporte
            además adoptan @p_mensaje_error (estándar de la migración 003). Conservan sus códigos
            de respuesta: el error general sigue siendo -99 en diagnósticos (allí -1 ya significa
            "la cita no existe") y 0 en contacto de soporte.
        sp_guardar_odontograma, sp_obtener_odontograma, sp_listar_odontogramas_por_paciente
            mismo texto que la migración 004, con la función en lugar de GETDATE() (regla de 24 horas).
      sp_guardar_token_recuperacion y sp_verificar_token_recuperacion no se tocan: solo los usa
      AuthRepository, que no está en uso (AuthController guarda los tokens en UTC).
    - Los datos existentes no se modifican: se registraron con el reloj de un servidor en Costa Rica.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar este script ANTES de publicar el código (la bitácora de los
    repositorios y los nuevos parámetros @p_mensaje_error usan la función y los procedimientos nuevos).
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* ---------- 1. Función ---------- */
-- Solo se crea si no existe: mientras algún DEFAULT la use, SQL Server no permite ALTER FUNCTION.
-- Para cambiarla en el futuro hay que quitar primero esos DEFAULT (sección 2) y volver a crearlos.
-- 'Central America Standard Time' es el nombre de Windows de UTC-6 sin horario de verano (Costa Rica).
IF OBJECT_ID('dbo.fn_ahora_costa_rica', 'FN') IS NULL
    EXEC(N'CREATE FUNCTION dbo.fn_ahora_costa_rica()
RETURNS DATETIME
AS
BEGIN
    RETURN CAST(SYSDATETIMEOFFSET() AT TIME ZONE ''Central America Standard Time'' AS DATETIME);
END');
GO

/* ---------- 2. Valores por defecto ---------- */
DECLARE @columnas TABLE (tabla SYSNAME, columna SYSNAME);
INSERT INTO @columnas (tabla, columna) VALUES
    (N'AyudaFAQ', N'fecha_creacion'),
    (N'BitacoraMovimientos', N'fecha_movimiento'),
    (N'ContactoSoporte', N'fecha_contacto'),
    (N'Diagnosticos', N'fecha_diagnostico'),
    (N'RecuperacionPassword', N'fecha_creacion'),
    (N'VersionInfo', N'fecha_creacion'),
    (N'Odontogramas', N'fecha_registro');

DECLARE @tabla SYSNAME, @columna SYSNAME, @restriccion SYSNAME, @definicion NVARCHAR(MAX), @sql NVARCHAR(MAX);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT tabla, columna FROM @columnas;
OPEN cur;
FETCH NEXT FROM cur INTO @tabla, @columna;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @restriccion = NULL;
    SET @definicion = NULL;

    SELECT @restriccion = dc.name, @definicion = dc.definition
    FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.' + QUOTENAME(@tabla)) AND c.name = @columna;

    IF COL_LENGTH(N'dbo.' + QUOTENAME(@tabla), @columna) IS NOT NULL
       AND (@definicion IS NULL OR @definicion NOT LIKE N'%fn_ahora_costa_rica%')
    BEGIN
        IF @restriccion IS NOT NULL
        BEGIN
            SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@tabla) + N' DROP CONSTRAINT ' + QUOTENAME(@restriccion) + N';';
            EXEC sys.sp_executesql @sql;
        END
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@tabla)
                 + N' ADD CONSTRAINT ' + QUOTENAME(N'DF_' + @tabla + N'_' + @columna)
                 + N' DEFAULT (dbo.fn_ahora_costa_rica()) FOR ' + QUOTENAME(@columna) + N';';
        EXEC sys.sp_executesql @sql;
    END

    FETCH NEXT FROM cur INTO @tabla, @columna;
END
CLOSE cur;
DEALLOCATE cur;
GO

/* ---------- 3. Diagnósticos y contacto de soporte ---------- */
-- Códigos sin cambios: 1 éxito, -1 la cita no existe, -2 ya existe diagnóstico para la cita,
-- -99 error (detalle en @p_mensaje_error; no mostrarlo al usuario)
ALTER PROCEDURE [dbo].[sp_guardar_diagnostico]
    @p_id_cita INT,
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_id_tratamiento INT = NULL,
    @p_comentario NVARCHAR(MAX) = NULL,
    @p_costo DECIMAL(10,2) = NULL,
    @p_imagen NVARCHAR(1000) = NULL,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Verificar que la cita existe
        IF NOT EXISTS (SELECT 1 FROM Citas WHERE id_cita = @p_id_cita)
        BEGIN
            SET @p_respuesta = -1; -- Cita no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END

        -- Verificar que no exista ya un diagnóstico para esta cita
        IF EXISTS (SELECT 1 FROM Diagnosticos WHERE id_cita = @p_id_cita)
        BEGIN
            SET @p_respuesta = -2; -- Ya existe diagnóstico para esta cita
            ROLLBACK TRANSACTION;
            RETURN;
        END

        INSERT INTO Diagnosticos (
            id_cita, id_paciente, id_doctor, id_tratamiento,
            comentario, costo, imagen, fecha_diagnostico
        ) VALUES (
            @p_id_cita, @p_id_paciente, @p_id_doctor, @p_id_tratamiento,
            @p_comentario, @p_costo, @p_imagen, dbo.fn_ahora_costa_rica()
        );

        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @p_respuesta = -99; -- Error general
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);

        -- Insertar en una tabla de logs si existe
        IF OBJECT_ID('ErrorLogs', 'U') IS NOT NULL
        BEGIN
            DECLARE @ErrorMsg NVARCHAR(4000) = ERROR_MESSAGE();
            DECLARE @ErrorNumber INT = ERROR_NUMBER();
            DECLARE @ErrorLine INT = ERROR_LINE();
            INSERT INTO ErrorLogs (ErrorMessage, ErrorNumber, ErrorLine, ErrorDate)
            VALUES (@ErrorMsg, @ErrorNumber, @ErrorLine, dbo.fn_ahora_costa_rica());
        END
    END CATCH
END
GO

-- Códigos sin cambios: 1 éxito, 0 no se encontró el diagnóstico, -1 la cita no existe,
-- -2 el paciente no existe, -3 el doctor no existe, -4 el tratamiento no existe,
-- -99 error (detalle en @p_mensaje_error; no mostrarlo al usuario)
ALTER PROCEDURE [dbo].[sp_actualizar_diagnostico]
    @p_id_diagnostico INT,
    @p_id_cita INT,
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_id_tratamiento INT = NULL,
    @p_comentario NVARCHAR(MAX) = NULL,
    @p_costo DECIMAL(10,2) = NULL,
    @p_imagen NVARCHAR(1000) = NULL,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Diagnosticos WHERE id_diagnostico = @p_id_diagnostico)
        BEGIN
            SET @p_respuesta = 0; -- No se encontró el diagnóstico
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Citas WHERE id_cita = @p_id_cita)
        BEGIN
            SET @p_respuesta = -1; -- Cita no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_id_paciente)
        BEGIN
            SET @p_respuesta = -2; -- Paciente no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Doctores WHERE id_doctor = @p_id_doctor)
        BEGIN
            SET @p_respuesta = -3; -- Doctor no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF @p_id_tratamiento IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM Tratamientos WHERE id_tratamiento = @p_id_tratamiento)
        BEGIN
            SET @p_respuesta = -4; -- Tratamiento no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END

        UPDATE Diagnosticos
        SET
            id_cita = @p_id_cita,
            id_paciente = @p_id_paciente,
            id_doctor = @p_id_doctor,
            id_tratamiento = @p_id_tratamiento,
            comentario = @p_comentario,
            costo = @p_costo,
            imagen = @p_imagen,
            fecha_diagnostico = dbo.fn_ahora_costa_rica()
        WHERE id_diagnostico = @p_id_diagnostico;

        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @p_respuesta = -99; -- Error general
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

-- Códigos sin cambios: 1 éxito, 0 error (detalle en @p_mensaje_error; no mostrarlo al usuario)
ALTER PROCEDURE [dbo].[sp_guardar_contacto_soporte]
    @nombre NVARCHAR(255),
    @email NVARCHAR(255),
    @asunto NVARCHAR(255),
    @mensaje NVARCHAR(MAX),
    @modulo_sistema NVARCHAR(100) = NULL,
    @prioridad NVARCHAR(50) = 'Media',
    @respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    BEGIN TRY
        INSERT INTO ContactoSoporte (
            nombre, email, asunto, mensaje,
            modulo_sistema, prioridad, fecha_contacto, estado
        ) VALUES (
            @nombre, @email, @asunto, @mensaje,
            @modulo_sistema, @prioridad, dbo.fn_ahora_costa_rica(), 'Pendiente'
        );

        SET @respuesta = 1; -- Éxito
    END TRY
    BEGIN CATCH
        SET @respuesta = 0; -- Error
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

/* ---------- 4. Odontograma (mismo texto que la migración 004, con la hora de Costa Rica) ---------- */
ALTER PROCEDURE dbo.sp_guardar_odontograma
    @p_id_diagnostico INT,
    @p_denticion      CHAR(1),
    @p_observaciones  NVARCHAR(1000) = NULL,
    @p_detalle        dbo.TipoOdontogramaDetalle READONLY,
    @p_id_odontograma INT = NULL OUTPUT,
    @p_respuesta      INT OUTPUT,
    @p_mensaje_error  NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;
    SET @p_id_odontograma = NULL;

    DECLARE @fecha_registro DATETIME;

    IF NOT EXISTS (SELECT 1 FROM dbo.Diagnosticos WHERE id_diagnostico = @p_id_diagnostico)
    BEGIN
        SET @p_respuesta = -2; -- Diagnóstico no encontrado
        RETURN;
    END

    -- Reglas de las marcas (las mismas se validan en C# con mensajes en español)
    IF @p_denticion IS NULL OR @p_denticion NOT IN ('P','T','M')
       OR EXISTS (
            SELECT 1
            FROM @p_detalle d
            LEFT JOIN dbo.OdontogramaDientes di ON di.numero_diente = d.numero_diente
            LEFT JOIN dbo.OdontogramaEstados e  ON e.codigo_estado  = d.codigo_estado
            WHERE di.numero_diente IS NULL                                          -- diente inexistente
               OR e.codigo_estado IS NULL                                           -- estado inexistente
               OR (e.ambito = 'C' AND (d.cara IS NULL OR d.cara NOT IN ('O','M','D','V','L')))
               OR (e.ambito = 'D' AND d.cara IS NOT NULL)                           -- ámbito incorrecto
               OR d.situacion NOT IN ('P','T')
               OR (e.situacion_fija IS NOT NULL AND d.situacion <> e.situacion_fija)
               OR (@p_denticion = 'P' AND di.denticion = 'T')                       -- fuera de la dentición
               OR (@p_denticion = 'T' AND di.denticion = 'P'))
       OR EXISTS (SELECT 1 FROM @p_detalle                                          -- marca repetida
                  GROUP BY numero_diente, cara, codigo_estado HAVING COUNT(*) > 1)
       OR EXISTS (SELECT 1 FROM @p_detalle a                                        -- diente ausente con otras marcas
                  JOIN @p_detalle b ON b.numero_diente = a.numero_diente AND b.codigo_estado <> 'AUSENTE'
                  WHERE a.codigo_estado = 'AUSENTE')
    BEGIN
        SET @p_respuesta = -4; -- Datos inválidos
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        -- UPDLOCK + HOLDLOCK: dos guardados simultáneos del mismo diagnóstico no crean dos odontogramas
        SELECT @p_id_odontograma = id_odontograma,
               @fecha_registro   = fecha_registro
        FROM dbo.Odontogramas WITH (UPDLOCK, HOLDLOCK)
        WHERE id_diagnostico = @p_id_diagnostico;

        IF @p_id_odontograma IS NULL
        BEGIN
            INSERT INTO dbo.Odontogramas (id_diagnostico, denticion, observaciones)
            VALUES (@p_id_diagnostico, @p_denticion, NULLIF(LTRIM(RTRIM(@p_observaciones)), N''));
            SET @p_id_odontograma = SCOPE_IDENTITY();
            SET @p_respuesta = 1; -- Creado
        END
        ELSE
        BEGIN
            -- Solo se puede editar durante 24 horas desde que se registró (hora de Costa Rica, dbo.fn_ahora_costa_rica)
            IF dbo.fn_ahora_costa_rica() >= DATEADD(HOUR, 24, @fecha_registro)
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = -3; -- Plazo de edición vencido
                RETURN;
            END

            UPDATE dbo.Odontogramas
               SET denticion = @p_denticion,
                   observaciones = NULLIF(LTRIM(RTRIM(@p_observaciones)), N''),
                   fecha_modificacion = dbo.fn_ahora_costa_rica()
             WHERE id_odontograma = @p_id_odontograma;

            DELETE FROM dbo.OdontogramaDetalle WHERE id_odontograma = @p_id_odontograma;
            SET @p_respuesta = 2; -- Actualizado
        END

        INSERT INTO dbo.OdontogramaDetalle (id_odontograma, numero_diente, cara, codigo_estado, situacion, nota)
        SELECT @p_id_odontograma, numero_diente, cara, codigo_estado, situacion, NULLIF(LTRIM(RTRIM(nota)), N'')
        FROM @p_detalle;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1;
        SET @p_id_odontograma = NULL;
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

-- Por id de odontograma o, si no se da, por id de diagnóstico.
-- Dos conjuntos de resultados: cabecera (0 o 1 fila) y marcas.
-- editable / editable_hasta: la regla de 24 horas calculada con la hora de Costa Rica (dbo.fn_ahora_costa_rica).
ALTER PROCEDURE dbo.sp_obtener_odontograma
    @p_id_odontograma INT = NULL,
    @p_id_diagnostico INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @id INT = @p_id_odontograma;
    IF @id IS NULL
        SELECT @id = id_odontograma FROM dbo.Odontogramas WHERE id_diagnostico = @p_id_diagnostico;

    SELECT o.id_odontograma, o.id_diagnostico, o.denticion, o.observaciones,
           o.fecha_registro, o.fecha_modificacion,
           DATEADD(HOUR, 24, o.fecha_registro) AS editable_hasta,
           CAST(CASE WHEN dbo.fn_ahora_costa_rica() < DATEADD(HOUR, 24, o.fecha_registro) THEN 1 ELSE 0 END AS BIT) AS editable,
           d.id_cita, c.fecha_hora AS fecha_cita,
           d.id_paciente, p.nombre AS paciente_nombre,
           d.id_doctor, doc.nombre AS doctor_nombre
    FROM dbo.Odontogramas o
    JOIN dbo.Diagnosticos d ON d.id_diagnostico = o.id_diagnostico
    JOIN dbo.Citas c        ON c.id_cita = d.id_cita
    JOIN dbo.Pacientes p    ON p.id_paciente = d.id_paciente
    JOIN dbo.Doctores doc   ON doc.id_doctor = d.id_doctor
    WHERE o.id_odontograma = @id;

    SELECT od.numero_diente, od.cara, od.codigo_estado, od.situacion, od.nota
    FROM dbo.OdontogramaDetalle od
    WHERE od.id_odontograma = @id
    ORDER BY od.numero_diente, od.cara, od.codigo_estado;
END
GO

-- Historial de un paciente; el primero de la lista es el último odontograma (por fecha de la cita)
ALTER PROCEDURE dbo.sp_listar_odontogramas_por_paciente
    @p_id_paciente INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT o.id_odontograma, o.id_diagnostico, d.id_cita, c.fecha_hora AS fecha_cita,
           doc.nombre AS doctor_nombre, o.denticion, o.fecha_registro, o.fecha_modificacion,
           CAST(CASE WHEN dbo.fn_ahora_costa_rica() < DATEADD(HOUR, 24, o.fecha_registro) THEN 1 ELSE 0 END AS BIT) AS editable,
           SUM(CASE WHEN od.situacion = 'P' THEN 1 ELSE 0 END) AS marcas_por_tratar,
           SUM(CASE WHEN od.situacion = 'T' THEN 1 ELSE 0 END) AS marcas_tratadas
    FROM dbo.Odontogramas o
    JOIN dbo.Diagnosticos d ON d.id_diagnostico = o.id_diagnostico
    JOIN dbo.Citas c        ON c.id_cita = d.id_cita
    JOIN dbo.Doctores doc   ON doc.id_doctor = d.id_doctor
    LEFT JOIN dbo.OdontogramaDetalle od ON od.id_odontograma = o.id_odontograma
    WHERE d.id_paciente = @p_id_paciente
    GROUP BY o.id_odontograma, o.id_diagnostico, d.id_cita, c.fecha_hora,
             doc.nombre, o.denticion, o.fecha_registro, o.fecha_modificacion
    ORDER BY c.fecha_hora DESC, o.id_odontograma DESC;
END
GO

