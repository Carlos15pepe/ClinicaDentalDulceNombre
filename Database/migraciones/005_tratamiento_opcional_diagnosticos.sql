/*
    MIGRACIÓN 005: Tratamiento opcional en los diagnósticos
    - Diagnosticos.id_tratamiento pasa de NOT NULL a NULL. El formulario de diagnóstico
      siempre lo presentó como opcional, pero la columna lo exigía: guardar un diagnóstico
      sin tratamiento fallaba con un error de base de datos.
    - La llave foránea hacia Tratamientos se mantiene: si viene un valor, debe existir.
    - No cambia ningún procedimiento: sp_guardar_diagnostico y sp_actualizar_diagnostico ya
      reciben @p_id_tratamiento = NULL, y todas las consultas que leen el tratamiento
      (sp_listar_diagnosticos, sp_obtener_diagnostico_por_id, por paciente, por fechas,
      por nombre y por cita) usan LEFT JOIN Tratamientos.
    - Los diagnósticos existentes no cambian (todos tienen tratamiento).
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar este script ANTES de publicar el código nuevo
    (el código nuevo permite guardar diagnósticos sin tratamiento).
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'dbo.Diagnosticos') AND name = N'id_tratamiento' AND is_nullable = 0)
BEGIN
    ALTER TABLE dbo.Diagnosticos ALTER COLUMN id_tratamiento INT NULL;
    PRINT N'Diagnosticos.id_tratamiento ahora admite NULL.';
END
ELSE
    PRINT N'Diagnosticos.id_tratamiento ya admitía NULL: no hay cambios.';
GO
