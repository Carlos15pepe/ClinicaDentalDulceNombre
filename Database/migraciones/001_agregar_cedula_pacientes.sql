/*
    MIGRACIÓN 001: Agregar cédula a Pacientes
    - Columna cedula VARCHAR(12) NULL (opcional: pacientes existentes y menores de edad)
    - Formato: cédula física costarricense, se guarda solo con dígitos (9), sin 0 inicial.
      Ejemplo: 1-0234-0567 se guarda como 102340567
    - Única cuando está presente (índice único filtrado)
    - Procedimientos actualizados. Nuevo código de respuesta: -3 = cédula ya registrada
    - El parámetro @p_cedula es opcional (DEFAULT NULL) para no romper llamadas existentes.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar este script ANTES de publicar el código nuevo.
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* 1. Columna */
IF COL_LENGTH('dbo.Pacientes', 'cedula') IS NULL
    ALTER TABLE dbo.Pacientes ADD cedula VARCHAR(12) NULL;
GO

/* 2. Formato: 9 dígitos, el primero de 1 a 9 */
IF OBJECT_ID('dbo.CK_Pacientes_cedula_formato', 'C') IS NULL
    ALTER TABLE dbo.Pacientes WITH CHECK ADD CONSTRAINT CK_Pacientes_cedula_formato
        CHECK (cedula IS NULL OR (LEN(cedula) = 9
                                  AND cedula NOT LIKE '%[^0-9]%'
                                  AND LEFT(cedula, 1) <> '0'));
GO

/* 3. Unicidad solo para cédulas registradas */
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'UX_Pacientes_cedula' AND object_id = OBJECT_ID('dbo.Pacientes'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Pacientes_cedula
        ON dbo.Pacientes(cedula) WHERE cedula IS NOT NULL;
GO

/* 4. Procedimientos de escritura */
ALTER PROCEDURE [dbo].[sp_guardar_paciente]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_cedula VARCHAR(20) = NULL,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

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
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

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
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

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
    END CATCH
END
GO

/* 5. Procedimientos de lectura: agregan la columna cedula */
ALTER PROCEDURE [dbo].[sp_listar_pacientes]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        p.id_paciente AS paciente_id,
        p.id_rol AS rol_id,
        p.nombre AS nombre,
        p.email AS email,
        p.telefono AS telefono,
        p.fecha_nacimiento AS fecha_nacimiento,
        p.direccion AS direccion,
        p.activo AS activo,
        p.cedula AS cedula,
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    ORDER BY p.nombre;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_paciente_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        p.id_paciente AS paciente_id,
        p.id_rol AS rol_id,
        p.nombre AS nombre,
        p.email AS email,
        p.telefono AS telefono,
        p.fecha_nacimiento AS fecha_nacimiento,
        p.direccion AS direccion,
        p.activo AS activo,
        p.cedula AS cedula,
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    WHERE p.id_paciente = @Id;
END
GO

ALTER PROCEDURE [dbo].[sp_obtener_paciente_por_email]
    @Email NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        p.id_paciente AS paciente_id,
        p.id_rol AS rol_id,
        p.nombre AS nombre,
        p.email AS email,
        p.telefono AS telefono,
        p.direccion AS direccion,
        p.fecha_nacimiento AS fecha_nacimiento,
        p.activo AS activo,
        p.cedula AS cedula,
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    WHERE p.email = @Email;
END
GO

ALTER PROCEDURE [dbo].[sp_buscar_pacientes_por_nombre]
    @p_busqueda VARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        p.id_paciente AS paciente_id,
        p.id_rol AS rol_id,
        p.nombre AS nombre,
        p.email AS email,
        p.telefono AS telefono,
        p.fecha_nacimiento AS fecha_nacimiento,
        p.direccion AS direccion,
        p.activo AS activo,
        p.cedula AS cedula,
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    WHERE p.nombre LIKE '%' + @p_busqueda + '%'
       OR p.cedula LIKE REPLACE(@p_busqueda, '-', '') + '%'
    ORDER BY p.nombre;
END
GO
