/*
    MIGRACIÓN 003: Detalle de errores en los procedimientos de escritura de pacientes
    - Nuevo parámetro @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT en:
        sp_guardar_paciente, sp_actualizar_paciente, sp_registrar_paciente_con_password
    - Cuando el procedimiento cae en el CATCH (@p_respuesta = -1), @p_mensaje_error trae
      número, procedimiento, línea y mensaje del error de SQL Server:
        'Error 2627 en sp_guardar_paciente, línea 30: Violation of UNIQUE KEY ...'
      En cualquier otro caso queda NULL.
    - La aplicación lo escribe en el log del servidor; al usuario solo se le muestra un
      mensaje genérico. El mensaje puede contener datos del registro (p. ej. el valor
      duplicado), por eso nunca se muestra en pantalla.
    - El parámetro es opcional (DEFAULT NULL) y va después de @p_respuesta: las llamadas
      existentes que no lo envían siguen funcionando.
    - La lógica de los procedimientos es la misma de la migración 001; solo cambia el
      CATCH y se agrega el parámetro.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar este script ANTES de publicar el código nuevo
    (el código nuevo envía @p_mensaje_error y falla si el procedimiento no lo tiene).
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

ALTER PROCEDURE [dbo].[sp_guardar_paciente]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_cedula VARCHAR(20) = NULL,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    -- Normalización defensiva (la aplicación ya envía solo dígitos)
    SET @p_cedula = NULLIF(REPLACE(REPLACE(LTRIM(RTRIM(@p_cedula)), '-', ''), ' ', ''), '');
    IF LEN(@p_cedula) = 10 AND LEFT(@p_cedula, 1) = '0'
        SET @p_cedula = SUBSTRING(@p_cedula, 2, 9);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email)
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe
        END
        ELSE IF @p_cedula IS NOT NULL AND EXISTS (SELECT 1 FROM Pacientes WHERE cedula = @p_cedula)
        BEGIN
            SET @p_respuesta = -3; -- Cédula ya existe
        END
        ELSE
        BEGIN
            INSERT INTO Pacientes (id_rol, nombre, email, telefono, fecha_nacimiento, direccion, activo, cedula)
            VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_fecha_nacimiento, @p_direccion, 1, @p_cedula);

            SET @p_respuesta = 1; -- Éxito
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error (incluye formato inválido o duplicado concurrente)
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

ALTER PROCEDURE [dbo].[sp_registrar_paciente_con_password]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_password_hash NVARCHAR(255),
    @p_cedula VARCHAR(20) = NULL,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    SET @p_cedula = NULLIF(REPLACE(REPLACE(LTRIM(RTRIM(@p_cedula)), '-', ''), ' ', ''), '');
    IF LEN(@p_cedula) = 10 AND LEFT(@p_cedula, 1) = '0'
        SET @p_cedula = SUBSTRING(@p_cedula, 2, 9);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email)
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe
        END
        ELSE IF @p_cedula IS NOT NULL AND EXISTS (SELECT 1 FROM Pacientes WHERE cedula = @p_cedula)
        BEGIN
            SET @p_respuesta = -3; -- Cédula ya existe
        END
        ELSE
        BEGIN
            INSERT INTO Pacientes (id_rol, nombre, email, telefono, fecha_nacimiento, direccion, activo, password_hash, cedula)
            VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_fecha_nacimiento, @p_direccion, 1, @p_password_hash, @p_cedula);

            SET @p_respuesta = 1; -- Éxito
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO

ALTER PROCEDURE [dbo].[sp_actualizar_paciente]
    @p_paciente_id INT,
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_activo BIT,
    @p_cedula VARCHAR(20) = NULL,
    @p_respuesta INT OUTPUT,
    @p_mensaje_error NVARCHAR(4000) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @p_mensaje_error = NULL;

    SET @p_cedula = NULLIF(REPLACE(REPLACE(LTRIM(RTRIM(@p_cedula)), '-', ''), ' ', ''), '');
    IF LEN(@p_cedula) = 10 AND LEFT(@p_cedula, 1) = '0'
        SET @p_cedula = SUBSTRING(@p_cedula, 2, 9);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_paciente_id)
        BEGIN
            SET @p_respuesta = -2; -- Paciente no encontrado
        END
        ELSE IF EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email AND id_paciente <> @p_paciente_id)
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe en otro paciente
        END
        ELSE IF @p_cedula IS NOT NULL
                AND EXISTS (SELECT 1 FROM Pacientes WHERE cedula = @p_cedula AND id_paciente <> @p_paciente_id)
        BEGIN
            SET @p_respuesta = -3; -- Cédula ya existe en otro paciente
        END
        ELSE
        BEGIN
            UPDATE Pacientes
            SET id_rol = @p_id_rol,
                nombre = @p_nombre,
                email = @p_email,
                telefono = @p_telefono,
                fecha_nacimiento = @p_fecha_nacimiento,
                direccion = @p_direccion,
                activo = @p_activo,
                cedula = @p_cedula
            WHERE id_paciente = @p_paciente_id;

            SET @p_respuesta = 1; -- Éxito
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
        SET @p_mensaje_error = LEFT(
            N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10))
            + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)')
            + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10))
            + N': ' + ERROR_MESSAGE(), 4000);
    END CATCH
END
GO
