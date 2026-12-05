/*
    MIGRACIÓN 004: Odontograma
    - Catálogos:
        OdontogramaDientes: 52 dientes en numeración FDI
            permanentes 11-18, 21-28, 31-38, 41-48 (denticion 'P')
            temporales  51-55, 61-65, 71-75, 81-85 (denticion 'T')
        OdontogramaEstados: 9 estados
            por cara ('C'):           Caries, Obturación, Sellante, Fractura
            por diente completo ('D'): Ausente, Extracción indicada, Corona, Endodoncia, Implante
            situacion_fija: Caries, Fractura y Extracción indicada siempre 'P' (rojo);
                            Ausente siempre 'T' (azul); los demás los elige el doctor.
    - Odontogramas: uno por diagnóstico (= uno por consulta), UNIQUE(id_diagnostico).
    - OdontogramaDetalle: marcas por cara (O, M, D, V, L) o por diente completo (cara NULL).
      situacion: 'P' = por tratar (rojo), 'T' = tratado/existente (azul).
    - Tipo dbo.TipoOdontogramaDetalle para enviar todas las marcas en una sola llamada.
    - Procedimientos (estándar de la migración 003: @p_respuesta y @p_mensaje_error):
        sp_guardar_odontograma
            1  creado
            2  actualizado (reemplaza todas las marcas)
           -1  error (detalle en @p_mensaje_error; no mostrarlo al usuario)
           -2  el diagnóstico no existe
           -3  plazo de edición vencido: solo se puede editar durante 24 horas desde
               fecha_registro; para corregir se registra un odontograma nuevo
           -4  datos inválidos (dentición, diente, cara, estado, situación o marca repetida)
        sp_obtener_odontograma               cabecera + marcas, por id o por diagnóstico
        sp_listar_odontogramas_por_paciente  historial; el primero es el último (fecha de la cita)
        sp_listar_catalogo_odontograma       estados para la barra de herramientas y la leyenda
      La bitácora (BitacoraMovimientos) la escribe el repositorio, como en las demás tablas.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar este script ANTES de publicar el código del odontograma.
    Si la aplicación no se conecta como db_owner, conceder EXECUTE sobre los procedimientos
    y sobre el tipo: GRANT EXECUTE ON TYPE::dbo.TipoOdontogramaDetalle TO <usuario>;
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* ---------- 1. Catálogo de dientes (FDI) ---------- */
IF OBJECT_ID('dbo.OdontogramaDientes', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OdontogramaDientes] (
        numero_diente TINYINT     NOT NULL CONSTRAINT PK_OdontogramaDientes PRIMARY KEY,
        cuadrante     TINYINT     NOT NULL,
        posicion      TINYINT     NOT NULL,
        denticion     CHAR(1)     NOT NULL CONSTRAINT CK_OdontogramaDientes_denticion CHECK (denticion IN ('P','T')),
        maxilar       CHAR(1)     NOT NULL CONSTRAINT CK_OdontogramaDientes_maxilar   CHECK (maxilar IN ('S','I')),
        grupo         VARCHAR(10) NOT NULL CONSTRAINT CK_OdontogramaDientes_grupo
                                           CHECK (grupo IN ('incisivo','canino','premolar','molar'))
    );
END
GO

-- Permanentes: cuadrantes 1-4, posiciones 1-8. Temporales: cuadrantes 5-8, posiciones 1-5.
INSERT INTO dbo.OdontogramaDientes (numero_diente, cuadrante, posicion, denticion, maxilar, grupo)
SELECT q.c * 10 + p.n, q.c, p.n, q.denticion, q.maxilar,
       CASE WHEN p.n <= 2 THEN 'incisivo'
            WHEN p.n = 3  THEN 'canino'
            WHEN q.denticion = 'P' AND p.n <= 5 THEN 'premolar'
            ELSE 'molar' END
FROM (VALUES (1,'P','S'),(2,'P','S'),(3,'P','I'),(4,'P','I'),
             (5,'T','S'),(6,'T','S'),(7,'T','I'),(8,'T','I')) AS q(c, denticion, maxilar)
JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8)) AS p(n)
  ON p.n <= CASE q.denticion WHEN 'P' THEN 8 ELSE 5 END
WHERE NOT EXISTS (SELECT 1 FROM dbo.OdontogramaDientes d WHERE d.numero_diente = q.c * 10 + p.n);
GO

/* ---------- 2. Catálogo de estados ---------- */
-- ambito: 'C' = cara, 'D' = diente completo.
-- situacion_fija: si no es NULL, el estado siempre lleva esa situación.
IF OBJECT_ID('dbo.OdontogramaEstados', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OdontogramaEstados] (
        codigo_estado  VARCHAR(20)  NOT NULL CONSTRAINT PK_OdontogramaEstados PRIMARY KEY,
        nombre         NVARCHAR(50) NOT NULL,
        ambito         CHAR(1)      NOT NULL CONSTRAINT CK_OdontogramaEstados_ambito    CHECK (ambito IN ('C','D')),
        situacion_fija CHAR(1)      NULL     CONSTRAINT CK_OdontogramaEstados_situacion CHECK (situacion_fija IN ('P','T')),
        orden          TINYINT      NOT NULL
    );
END
GO

-- MERGE para que una nueva ejecución corrija nombres/reglas si cambiaron
MERGE dbo.OdontogramaEstados AS destino
USING (VALUES
    ('CARIES',              N'Caries',              'C', 'P',  1),
    ('OBTURACION',          N'Obturación',          'C', NULL, 2),
    ('SELLANTE',            N'Sellante',            'C', NULL, 3),
    ('FRACTURA',            N'Fractura',            'C', 'P',  4),
    ('AUSENTE',             N'Ausente',             'D', 'T',  5),
    ('EXTRACCION_INDICADA', N'Extracción indicada', 'D', 'P',  6),
    ('CORONA',              N'Corona',              'D', NULL, 7),
    ('ENDODONCIA',          N'Endodoncia',          'D', NULL, 8),
    ('IMPLANTE',            N'Implante',            'D', NULL, 9)
) AS origen (codigo_estado, nombre, ambito, situacion_fija, orden)
ON destino.codigo_estado = origen.codigo_estado
WHEN MATCHED THEN
    UPDATE SET nombre = origen.nombre, ambito = origen.ambito,
               situacion_fija = origen.situacion_fija, orden = origen.orden
WHEN NOT MATCHED BY TARGET THEN
    INSERT (codigo_estado, nombre, ambito, situacion_fija, orden)
    VALUES (origen.codigo_estado, origen.nombre, origen.ambito, origen.situacion_fija, origen.orden);
GO

/* ---------- 3. Odontogramas: uno por diagnóstico ---------- */
-- denticion: 'P' permanente, 'T' temporal, 'M' mixta (define qué dientes se pueden marcar)
IF OBJECT_ID('dbo.Odontogramas', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Odontogramas] (
        id_odontograma     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Odontogramas PRIMARY KEY,
        id_diagnostico     INT            NOT NULL
            CONSTRAINT FK_Odontogramas_Diagnosticos REFERENCES dbo.Diagnosticos (id_diagnostico)
            CONSTRAINT UQ_Odontogramas_diagnostico UNIQUE,
        denticion          CHAR(1)        NOT NULL CONSTRAINT CK_Odontogramas_denticion CHECK (denticion IN ('P','T','M')),
        observaciones      NVARCHAR(1000) NULL,  -- visibles para el paciente
        fecha_registro     DATETIME       NOT NULL CONSTRAINT DF_Odontogramas_fecha_registro DEFAULT (GETDATE()),
        fecha_modificacion DATETIME       NULL
    );
END
GO

/* ---------- 4. Marcas ---------- */
-- cara NULL = diente completo. O oclusal/incisal, M mesial, D distal, V vestibular, L lingual/palatina
IF OBJECT_ID('dbo.OdontogramaDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OdontogramaDetalle] (
        id_detalle     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OdontogramaDetalle PRIMARY KEY,
        id_odontograma INT           NOT NULL
            CONSTRAINT FK_OdontogramaDetalle_Odontogramas REFERENCES dbo.Odontogramas (id_odontograma) ON DELETE CASCADE,
        numero_diente  TINYINT       NOT NULL
            CONSTRAINT FK_OdontogramaDetalle_Dientes REFERENCES dbo.OdontogramaDientes (numero_diente),
        cara           CHAR(1)       NULL CONSTRAINT CK_OdontogramaDetalle_cara CHECK (cara IN ('O','M','D','V','L')),
        codigo_estado  VARCHAR(20)   NOT NULL
            CONSTRAINT FK_OdontogramaDetalle_Estados REFERENCES dbo.OdontogramaEstados (codigo_estado),
        situacion      CHAR(1)       NOT NULL CONSTRAINT CK_OdontogramaDetalle_situacion CHECK (situacion IN ('P','T')),
        nota           NVARCHAR(200) NULL,
        CONSTRAINT UQ_OdontogramaDetalle_marca UNIQUE (id_odontograma, numero_diente, cara, codigo_estado)
    );
END
GO

/* ---------- 5. Índice para el historial por paciente ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_Diagnosticos_id_paciente' AND object_id = OBJECT_ID('dbo.Diagnosticos'))
    CREATE NONCLUSTERED INDEX IX_Diagnosticos_id_paciente ON dbo.Diagnosticos (id_paciente);
GO

/* ---------- 6. Tipo de tabla para enviar las marcas ---------- */
IF TYPE_ID('dbo.TipoOdontogramaDetalle') IS NULL
    CREATE TYPE dbo.TipoOdontogramaDetalle AS TABLE (
        numero_diente TINYINT       NOT NULL,
        cara          CHAR(1)       NULL,
        codigo_estado VARCHAR(20)   NOT NULL,
        situacion     CHAR(1)       NOT NULL,
        nota          NVARCHAR(200) NULL
    );
GO

/* ---------- 7. Procedimientos ---------- */
-- Se crean vacíos si no existen y luego se alteran: el script es repetible sin CREATE OR ALTER
IF OBJECT_ID('dbo.sp_guardar_odontograma', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_guardar_odontograma] AS RETURN 0');
IF OBJECT_ID('dbo.sp_obtener_odontograma', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_obtener_odontograma] AS RETURN 0');
IF OBJECT_ID('dbo.sp_listar_odontogramas_por_paciente', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_listar_odontogramas_por_paciente] AS RETURN 0');
IF OBJECT_ID('dbo.sp_listar_catalogo_odontograma', 'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[sp_listar_catalogo_odontograma] AS RETURN 0');
GO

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
            -- Solo se puede editar durante 24 horas desde que se registró (reloj del servidor SQL)
            IF GETDATE() >= DATEADD(HOUR, 24, @fecha_registro)
            BEGIN
                ROLLBACK TRANSACTION;
                SET @p_respuesta = -3; -- Plazo de edición vencido
                RETURN;
            END

            UPDATE dbo.Odontogramas
               SET denticion = @p_denticion,
                   observaciones = NULLIF(LTRIM(RTRIM(@p_observaciones)), N''),
                   fecha_modificacion = GETDATE()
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
-- editable / editable_hasta: la regla de 24 horas calculada con el reloj del servidor SQL.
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
           CAST(CASE WHEN GETDATE() < DATEADD(HOUR, 24, o.fecha_registro) THEN 1 ELSE 0 END AS BIT) AS editable,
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
           CAST(CASE WHEN GETDATE() < DATEADD(HOUR, 24, o.fecha_registro) THEN 1 ELSE 0 END AS BIT) AS editable,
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

ALTER PROCEDURE dbo.sp_listar_catalogo_odontograma
AS
BEGIN
    SET NOCOUNT ON;

    SELECT codigo_estado, nombre, ambito, situacion_fija
    FROM dbo.OdontogramaEstados
    ORDER BY orden;
END
GO
