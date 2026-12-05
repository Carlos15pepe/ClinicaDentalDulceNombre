/*
    MIGRACIÓN 002: Eliminar contraseñas guardadas en texto plano
    - AuthController ya no compara contraseñas en texto plano: un password_hash que no
      es un hash de Identity nunca permite iniciar sesión.
    - Este script pone password_hash = NULL solo en los doctores y pacientes cuyo
      password_hash es texto plano, para que la contraseña deje de estar legible en la BD.
    - Clasificación (la misma de la consulta de diagnóstico). Se considera TEXTO PLANO
      todo valor no vacío que NO sea:
        * hash Identity V3: 84 caracteres Base64 que empiezan con 'AQAAAA' y terminan en '=='
        * hash Identity V2: 68 caracteres Base64 que empiezan con 'A[A-P]' y terminan en '=='
        * hash PBKDF2 propio de Models/PasswordHasher.cs: 'iteraciones.salt.key'
        * cualquier otro Base64 bien formado (hoy tampoco permite iniciar sesión)
    - No se modifican hashes válidos ni contraseñas vacías. Se afectan usuarios activos
      e inactivos.
    - Cada usuario afectado queda registrado en BitacoraMovimientos.
    - Los afectados recuperan el acceso con "Olvidé mi contraseña" (funciona con
      password_hash NULL y guarda un hash de Identity válido).
    - Todo se hace en una transacción: si algo falla, no cambia nada.
    - POR DEFECTO ES UN ENSAYO (@solo_simular = 1): muestra las filas que cambiaría y
      deshace la transacción, para que nadie la aplique por accidente. Para aplicarla
      de verdad, cambie a @solo_simular = 0.
    - YA APLICADA en bdClinicaDental (la consulta de verificación quedó vacía).
    El script se puede ejecutar más de una vez (la segunda vez no encuentra filas).
    Orden de despliegue: publicar primero el código que quita la comparación en texto
    plano y luego ejecutar este script (el orden inverso también es seguro: con
    password_hash NULL el login antiguo tampoco deja entrar).
    ANTES de ejecutarlo, guarde la lista de afectados (tabla, id, nombre, email) para
    avisarles que deben usar "Olvidé mi contraseña".
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @solo_simular BIT = 1;   -- 1 = ensayo (por defecto): muestra el resultado y hace ROLLBACK; 0 = aplicar

DECLARE @afectados TABLE (
    tabla  VARCHAR(20) NOT NULL,
    id     INT         NOT NULL,
    activo BIT         NULL
);
DECLARE @filas_doctores  INT = 0;
DECLARE @filas_pacientes INT = 0;

BEGIN TRY
    BEGIN TRANSACTION;

    /* 1. Doctores con contraseña en texto plano */
    UPDATE d
       SET password_hash = NULL
    OUTPUT 'Doctores', inserted.id_doctor, inserted.activo INTO @afectados (tabla, id, activo)
      FROM dbo.Doctores AS d
     WHERE d.password_hash IS NOT NULL AND d.password_hash <> N''
       AND NOT (DATALENGTH(d.password_hash) / 2 = 84
                AND d.password_hash COLLATE Latin1_General_BIN LIKE N'AQAAAA%=='
                AND d.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=]%')
       AND NOT (DATALENGTH(d.password_hash) / 2 = 68
                AND d.password_hash COLLATE Latin1_General_BIN LIKE N'A[A-P]%=='
                AND d.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=]%')
       AND NOT (d.password_hash COLLATE Latin1_General_BIN LIKE N'[0-9]%.%.%'
                AND d.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=.]%')
       AND NOT ((DATALENGTH(d.password_hash) / 2) % 4 = 0
                AND d.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=]%');
    SET @filas_doctores = @@ROWCOUNT;

    /* 2. Pacientes con contraseña en texto plano */
    UPDATE p
       SET password_hash = NULL
    OUTPUT 'Pacientes', inserted.id_paciente, inserted.activo INTO @afectados (tabla, id, activo)
      FROM dbo.Pacientes AS p
     WHERE p.password_hash IS NOT NULL AND p.password_hash <> N''
       AND NOT (DATALENGTH(p.password_hash) / 2 = 84
                AND p.password_hash COLLATE Latin1_General_BIN LIKE N'AQAAAA%=='
                AND p.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=]%')
       AND NOT (DATALENGTH(p.password_hash) / 2 = 68
                AND p.password_hash COLLATE Latin1_General_BIN LIKE N'A[A-P]%=='
                AND p.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=]%')
       AND NOT (p.password_hash COLLATE Latin1_General_BIN LIKE N'[0-9]%.%.%'
                AND p.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=.]%')
       AND NOT ((DATALENGTH(p.password_hash) / 2) % 4 = 0
                AND p.password_hash COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Za-z0-9+/=]%');
    SET @filas_pacientes = @@ROWCOUNT;

    /* 3. Bitácora: un movimiento por usuario afectado (mismo formato que los repositorios) */
    INSERT INTO dbo.BitacoraMovimientos (tipoOperacion, nombre_tabla, id_registro_afectado, detalle)
    SELECT 'UPDATE', tabla, id,
           'Migración 002: contraseña en texto plano eliminada (password_hash = NULL). '
           + 'El usuario debe recuperar el acceso con "Olvidé mi contraseña".'
      FROM @afectados;

    IF @solo_simular = 1
        ROLLBACK TRANSACTION;
    ELSE
        COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    PRINT 'ERROR: no se aplicó ningún cambio.';
    THROW;
END CATCH;

/* 4. Resultado (las variables de tabla conservan los datos aunque haya ROLLBACK) */
PRINT CASE WHEN @solo_simular = 1
           THEN 'ENSAYO (@solo_simular = 1): se hizo ROLLBACK, no se guardó ningún cambio.'
           ELSE 'Cambios guardados (COMMIT).' END;
PRINT 'Doctores actualizados:  ' + CAST(@filas_doctores  AS VARCHAR(10));
PRINT 'Pacientes actualizados: ' + CAST(@filas_pacientes AS VARCHAR(10));
PRINT 'Movimientos de bitácora: ' + CAST(@filas_doctores + @filas_pacientes AS VARCHAR(10));

SELECT tabla,
       SUM(CASE WHEN activo = 1 THEN 1 ELSE 0 END) AS activos,
       SUM(CASE WHEN activo = 1 THEN 0 ELSE 1 END) AS inactivos,
       COUNT(*)                                     AS filas_cambiadas
  FROM @afectados
 GROUP BY tabla
 ORDER BY tabla;
GO
