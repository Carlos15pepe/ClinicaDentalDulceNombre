/*
    DIAGNÓSTICO: sp_registrar_paciente_con_password devuelve -1 (cae en su CATCH)

    QUÉ HACE
      1. Contexto (solo lectura): servidor/BD, versión real del SP en la base, opciones SET con
         que se creó, columna/CHECK/índices de Pacientes, Roles, FKs, triggers y datos existentes.
      2. Réplica del INSERT del SP, con las mismas validaciones previas, dentro de
         BEGIN TRANSACTION ... ROLLBACK, imprimiendo ERROR_NUMBER(), ERROR_MESSAGE() y ERROR_LINE().
      3. Ejecuta el SP real dentro de una transacción que también termina en ROLLBACK.
      4. Verifica que no quedaron datos.

    SEGURIDAD
      - Todo cambio de datos ocurre dentro de una transacción que termina en ROLLBACK.
      - No crea, altera ni borra objetos.
      - Efecto secundario inevitable: si el INSERT llega a ejecutarse, el IDENTITY de Pacientes
        avanza (queda un hueco en id_paciente). ROLLBACK no devuelve valores de IDENTITY.

    CÓMO EJECUTARLO
      En SSMS, conectado a la MISMA instancia y base que usa la app
      (appsettings.json: Server=Carlos\SQLEXPRESS; Database=bdClinicaDental).
      Ejecutar todo el script (F5) y revisar la pestaña "Mensajes" y la de "Resultados".
      ERROR_LINE() cuenta desde el inicio del lote, es decir, desde la línea siguiente al último GO.
*/
USE [bdClinicaDental]
GO
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

/* ===================================================================================
   1. CONTEXTO (solo lectura)
   =================================================================================== */
PRINT '=== 1. CONTEXTO ===';
PRINT 'Servidor: ' + @@SERVERNAME + '   Base: ' + DB_NAME();

SELECT name AS base, compatibility_level, collation_name
FROM sys.databases WHERE name = DB_NAME();

-- 1a. Parámetros del SP tal como está en la base (debe incluir @p_cedula si se aplicó la migración 001)
SELECT p.parameter_id, p.name, TYPE_NAME(p.user_type_id) AS tipo, p.max_length, p.has_default_value, p.is_output
FROM sys.parameters p
WHERE p.object_id = OBJECT_ID('dbo.sp_registrar_paciente_con_password')
ORDER BY p.parameter_id;

-- 1b. Opciones con que se crearon los SP. Ambas deben ser 1: con un índice filtrado
--     (UX_Pacientes_cedula), un SP creado con QUOTED_IDENTIFIER OFF falla al insertar (error 1934).
SELECT OBJECT_NAME(object_id) AS procedimiento, uses_ansi_nulls, uses_quoted_identifier
FROM sys.sql_modules
WHERE object_id IN (OBJECT_ID('dbo.sp_registrar_paciente_con_password'),
                    OBJECT_ID('dbo.sp_guardar_paciente'),
                    OBJECT_ID('dbo.sp_actualizar_paciente'));

-- 1c. Código real del SP en la base (comparar con Database/migraciones/001_agregar_cedula_pacientes.sql)
EXEC sp_helptext 'dbo.sp_registrar_paciente_con_password';
GO

-- 1d. Columnas, CHECK e índices de Pacientes
SELECT c.name AS columna, TYPE_NAME(c.user_type_id) AS tipo, c.max_length, c.is_nullable
FROM sys.columns c
WHERE c.object_id = OBJECT_ID('dbo.Pacientes')
ORDER BY c.column_id;

SELECT name AS check_constraint, definition, is_disabled, is_not_trusted
FROM sys.check_constraints
WHERE parent_object_id = OBJECT_ID('dbo.Pacientes');

SELECT name AS indice, type_desc, is_unique, is_unique_constraint, has_filter, filter_definition
FROM sys.indexes
WHERE object_id = OBJECT_ID('dbo.Pacientes') AND name IS NOT NULL;
GO

-- 1e. Claves foráneas y Roles. AuthController.Register envía @p_id_rol = 3 fijo;
--     Roles.id_rol es IDENTITY y el esquema no trae datos, así que el 3 puede no existir
--     o no ser "Paciente" en esta base.
SELECT fk.name AS foreign_key, OBJECT_NAME(fk.referenced_object_id) AS tabla_referenciada,
       fk.is_disabled, fk.is_not_trusted
FROM sys.foreign_keys fk
WHERE fk.parent_object_id = OBJECT_ID('dbo.Pacientes');

SELECT id_rol, nombre_rol FROM dbo.Roles ORDER BY id_rol;

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE id_rol = 3)
    PRINT '*** ATENCIÓN: no existe Roles.id_rol = 3. El INSERT fallará por la FK (error 547).';
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE id_rol = 3 AND nombre_rol = 'Paciente')
    PRINT '*** ATENCIÓN: Roles.id_rol = 3 existe pero no se llama "Paciente". El registro asignaría otro rol.';
ELSE
    PRINT 'OK: Roles.id_rol = 3 es "Paciente".';

-- 1f. Triggers sobre Pacientes (el esquema inicial no tiene ninguno)
SELECT name AS trigger_name, is_disabled, is_instead_of_trigger
FROM sys.triggers
WHERE parent_id = OBJECT_ID('dbo.Pacientes');
GO

-- 1g. Datos que ya existan con ese email o cédula (en cualquier estado)
SELECT 'Pacientes' AS tabla, id_paciente AS id, email, cedula, activo
FROM dbo.Pacientes
WHERE email = 'juan.prueba1@test.com' OR cedula = '111112222';

SELECT 'Doctores' AS tabla, id_doctor AS id, email, activo
FROM dbo.Doctores
WHERE email = 'juan.prueba1@test.com';
GO

/* ===================================================================================
   2. RÉPLICA DEL INSERT DEL SP, CON ERRORES VISIBLES
   El SP real atrapa el error y solo devuelve -1; aquí se ejecuta la misma lógica y se
   imprime el error. Se imitan las opciones SET de la app: Microsoft.Data.SqlClient se
   conecta con ARITHABORT OFF, mientras que SSMS usa ON por defecto.
   =================================================================================== */
PRINT '';
PRINT '=== 2. RÉPLICA DEL INSERT (opciones SET como la app) ===';
SET ARITHABORT OFF;

DECLARE @p_id_rol           INT           = 3;    -- valor fijo que envía AuthController.Register
DECLARE @p_nombre           VARCHAR(255)  = 'Juan Pérez Mora';
DECLARE @p_email            VARCHAR(255)  = 'juan.prueba1@test.com';
DECLARE @p_telefono         VARCHAR(20)   = '88881234';
DECLARE @p_fecha_nacimiento DATE          = '1990-03-15';
DECLARE @p_direccion        VARCHAR(MAX)  = 'Dirección de prueba (diagnóstico)';  -- el SP usa TEXT; TEXT no se permite en variables locales
DECLARE @p_password_hash    NVARCHAR(255) = N'AQAAAAIAAYagAAAAEDiagnosticoNoEsUnHashRealSoloParaProbarElInsertDePacientes0000==';
DECLARE @p_cedula           VARCHAR(20)   = '111112222';

-- Misma normalización que el SP
SET @p_cedula = NULLIF(REPLACE(REPLACE(LTRIM(RTRIM(@p_cedula)), '-', ''), ' ', ''), '');
IF LEN(@p_cedula) = 10 AND LEFT(@p_cedula, 1) = '0'
    SET @p_cedula = SUBSTRING(@p_cedula, 2, 9);

BEGIN TRANSACTION;
BEGIN TRY
    IF EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email)
    BEGIN
        PRINT 'El SP devolvería 0: el email ya existe en Pacientes (ver 1g). No se intenta el INSERT.';
    END
    ELSE IF @p_cedula IS NOT NULL AND EXISTS (SELECT 1 FROM Pacientes WHERE cedula = @p_cedula)
    BEGIN
        PRINT 'El SP devolvería -3: la cédula ya existe en Pacientes (ver 1g). No se intenta el INSERT.';
    END
    ELSE
    BEGIN
        INSERT INTO Pacientes (id_rol, nombre, email, telefono, fecha_nacimiento, direccion, activo, password_hash, cedula)
        VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_fecha_nacimiento, @p_direccion, 1, @p_password_hash, @p_cedula);

        PRINT 'INSERT correcto (se revertirá). id_paciente generado = ' + CAST(SCOPE_IDENTITY() AS VARCHAR(20));
    END
END TRY
BEGIN CATCH
    PRINT '*** EL INSERT FALLÓ ***';
    PRINT 'ERROR_NUMBER    : ' + CAST(ERROR_NUMBER() AS VARCHAR(10));
    PRINT 'ERROR_SEVERITY  : ' + CAST(ERROR_SEVERITY() AS VARCHAR(10));
    PRINT 'ERROR_STATE     : ' + CAST(ERROR_STATE() AS VARCHAR(10));
    PRINT 'ERROR_LINE      : ' + CAST(ERROR_LINE() AS VARCHAR(10)) + '  (contada desde el último GO)';
    PRINT 'ERROR_PROCEDURE : ' + ISNULL(ERROR_PROCEDURE(), '(ninguno: el error ocurrió en este lote)');
    PRINT 'ERROR_MESSAGE   : ' + ERROR_MESSAGE();
    PRINT 'XACT_STATE      : ' + CAST(XACT_STATE() AS VARCHAR(5));
END CATCH;

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT 'ROLLBACK realizado. @@TRANCOUNT = ' + CAST(@@TRANCOUNT AS VARCHAR(5));
SET ARITHABORT ON;
GO

/* ===================================================================================
   3. EL SP REAL, DENTRO DE UNA TRANSACCIÓN QUE TERMINA EN ROLLBACK
   - Si el SP funciona, su COMMIT interno solo cierra el nivel anidado y el ROLLBACK
     de este script deshace el INSERT.
   - Si el SP cae en su CATCH, su ROLLBACK deshace TODA la transacción (también la de
     este script) y SQL Server lanza el error 266 al salir del EXEC. Es esperado:
     confirma que el SP falló. El detalle del error está en la sección 2.
   Si la sección 2 funciona pero el SP devuelve -1, el problema está en el SP de la base
   (ver 1b y 1c), no en los datos.
   =================================================================================== */
PRINT '';
PRINT '=== 3. SP REAL (opciones SET como la app) ===';
SET ARITHABORT OFF;

DECLARE @resp INT = NULL;

BEGIN TRANSACTION;
BEGIN TRY
    EXEC dbo.sp_registrar_paciente_con_password
        @p_id_rol           = 3,
        @p_nombre           = 'Juan Pérez Mora',
        @p_email            = 'juan.prueba1@test.com',
        @p_telefono         = '88881234',
        @p_fecha_nacimiento = '1990-03-15',
        @p_direccion        = 'Dirección de prueba (diagnóstico)',
        @p_password_hash    = N'AQAAAAIAAYagAAAAEDiagnosticoNoEsUnHashRealSoloParaProbarElInsertDePacientes0000==',
        @p_cedula           = '111112222',
        @p_respuesta        = @resp OUTPUT;

    PRINT 'El SP devolvió @p_respuesta = ' + ISNULL(CAST(@resp AS VARCHAR(10)), 'NULL');
END TRY
BEGIN CATCH
    PRINT 'Error al salir del SP (266 = el SP hizo ROLLBACK, es decir, cayó en su CATCH):';
    PRINT 'ERROR_NUMBER  : ' + CAST(ERROR_NUMBER() AS VARCHAR(10));
    PRINT 'ERROR_MESSAGE : ' + ERROR_MESSAGE();
    PRINT '@p_respuesta  : ' + ISNULL(CAST(@resp AS VARCHAR(10)), 'NULL');
END CATCH;

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT 'ROLLBACK realizado. @@TRANCOUNT = ' + CAST(@@TRANCOUNT AS VARCHAR(5));
SET ARITHABORT ON;
GO

/* ===================================================================================
   4. VERIFICACIÓN: no debe haber quedado nada nuevo
   (si 1g ya mostraba filas, deben ser las mismas)
   =================================================================================== */
PRINT '';
PRINT '=== 4. VERIFICACIÓN ===';
SELECT 'Después del diagnóstico' AS momento, id_paciente, email, cedula, activo
FROM dbo.Pacientes
WHERE email = 'juan.prueba1@test.com' OR cedula = '111112222';

IF @@TRANCOUNT > 0
BEGIN
    ROLLBACK TRANSACTION;
    PRINT 'Había una transacción abierta; se revirtió.';
END
PRINT 'Diagnóstico terminado. @@TRANCOUNT = ' + CAST(@@TRANCOUNT AS VARCHAR(5));
GO

/*
    CÓMO LEER EL RESULTADO DE LA SECCIÓN 2 (ERROR_NUMBER)
      547        Conflicto con FK o CHECK. El mensaje nombra la restricción:
                   - FK hacia Roles (id_rol)  -> Roles.id_rol = 3 no existe (ver 1e)
                   - CK_Pacientes_cedula_formato -> el CHECK de la base es distinto al de la migración (ver 1d)
      2627/2601  Clave única duplicada (UQ de email o UX_Pacientes_cedula) que la validación previa no detectó.
      1934       Opciones SET incorrectas para el índice filtrado UX_Pacientes_cedula (el mensaje dice cuál).
      515        NULL en una columna NOT NULL (una columna nueva en la base que el SP no llena; ver 1d).
      2628/8152  Texto truncado (alguna columna más corta en la base que en el esquema; ver 1d).
      Otro número con ERROR_PROCEDURE = nombre de un trigger -> el error viene de un trigger (ver 1f).
*/
