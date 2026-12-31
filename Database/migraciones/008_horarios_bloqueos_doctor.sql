/*
    MIGRACIÓN 008: Horarios de atención y bloqueos de los doctores
    - HorariosDoctor: franjas semanales de atención de cada doctor.
        dia_semana: 0 = domingo, 1 = lunes, ... 6 = sábado (igual que DayOfWeek en C#).
            En SQL no usar DATEPART(WEEKDAY) directo, porque depende de SET DATEFIRST; usar
            (DATEDIFF(DAY, '19000107', fecha) % 7), que da 0 en domingo (7/1/1900 fue domingo).
        Un doctor puede tener varias franjas el mismo día (8:00-12:00 y 13:00-17:00), pero no dos
        que empiecen a la misma hora (UQ_HorariosDoctor_franja).
        hora_fin debe ser mayor que hora_inicio: una franja no puede cruzar la medianoche.
    - BloqueosDoctor: períodos en los que no se atiende (vacaciones, feriados, reuniones).
        id_doctor NULL = toda la clínica. Fechas en hora de Costa Rica (migración 006).
        fecha_hora_fin debe ser mayor que fecha_hora_inicio. El fin no se incluye: un feriado
        de día completo va de las 00:00 de ese día a las 00:00 del día siguiente.
    - Un CHECK solo ve su propia fila: que dos franjas del mismo día no se traslapen
      (8:00-12:00 y 11:00-15:00) se debe validar en el procedimiento que las guarde.
    - Las tablas quedan vacías y la agenda no cambia: los procedimientos de citas todavía no
      las consultan. Esta migración no crea procedimientos.
    El script se puede ejecutar más de una vez.
    Orden de despliegue: ejecutar este script ANTES de publicar el código de horarios.
*/
USE [bdClinicaDental]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* ---------- 1. Horarios semanales ---------- */
-- El índice de UQ_HorariosDoctor_franja también sirve para buscar por doctor y día
IF OBJECT_ID('dbo.HorariosDoctor', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[HorariosDoctor] (
        id_horario  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HorariosDoctor PRIMARY KEY,
        id_doctor   INT     NOT NULL
            CONSTRAINT FK_HorariosDoctor_Doctores REFERENCES dbo.Doctores (id_doctor),
        dia_semana  TINYINT NOT NULL CONSTRAINT CK_HorariosDoctor_dia_semana CHECK (dia_semana BETWEEN 0 AND 6),
        hora_inicio TIME(0) NOT NULL,
        hora_fin    TIME(0) NOT NULL,
        CONSTRAINT CK_HorariosDoctor_horas  CHECK (hora_fin > hora_inicio),
        CONSTRAINT UQ_HorariosDoctor_franja UNIQUE (id_doctor, dia_semana, hora_inicio)
    );
END
GO

/* ---------- 2. Bloqueos ---------- */
-- id_doctor NULL = toda la clínica
IF OBJECT_ID('dbo.BloqueosDoctor', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BloqueosDoctor] (
        id_bloqueo        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BloqueosDoctor PRIMARY KEY,
        id_doctor         INT           NULL
            CONSTRAINT FK_BloqueosDoctor_Doctores REFERENCES dbo.Doctores (id_doctor),
        fecha_hora_inicio DATETIME      NOT NULL,
        fecha_hora_fin    DATETIME      NOT NULL,
        motivo            NVARCHAR(200) NOT NULL,
        CONSTRAINT CK_BloqueosDoctor_fechas CHECK (fecha_hora_fin > fecha_hora_inicio)
    );
END
GO

/* ---------- 3. Índice para buscar bloqueos por doctor y fecha ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_BloqueosDoctor_doctor_fecha' AND object_id = OBJECT_ID('dbo.BloqueosDoctor'))
    CREATE INDEX IX_BloqueosDoctor_doctor_fecha ON dbo.BloqueosDoctor (id_doctor, fecha_hora_inicio) INCLUDE (fecha_hora_fin);
GO
