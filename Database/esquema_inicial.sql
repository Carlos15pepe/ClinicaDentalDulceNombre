USE [bdClinicaDental]
GO
/****** Object:  Table [dbo].[AyudaFAQ]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AyudaFAQ](
	[id_faq] [int] IDENTITY(1,1) NOT NULL,
	[pregunta] [nvarchar](500) NOT NULL,
	[respuesta] [nvarchar](max) NOT NULL,
	[categoria] [nvarchar](100) NOT NULL,
	[orden] [int] NULL,
	[es_activo] [bit] NULL,
	[fecha_creacion] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_faq] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[BitacoraMovimientos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[BitacoraMovimientos](
	[id_bitacora] [int] IDENTITY(1,1) NOT NULL,
	[fecha_movimiento] [datetime] NULL,
	[tipoOperacion] [varchar](50) NOT NULL,
	[nombre_tabla] [varchar](100) NOT NULL,
	[id_registro_afectado] [int] NOT NULL,
	[detalle] [text] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_bitacora] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Citas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Citas](
	[id_cita] [int] IDENTITY(1,1) NOT NULL,
	[id_paciente] [int] NOT NULL,
	[id_doctor] [int] NOT NULL,
	[fecha_hora] [datetime] NOT NULL,
	[motivo] [text] NULL,
	[estado] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[id_cita] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ContactoSoporte]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ContactoSoporte](
	[id_contacto] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [nvarchar](255) NOT NULL,
	[email] [nvarchar](255) NOT NULL,
	[asunto] [nvarchar](255) NOT NULL,
	[mensaje] [nvarchar](max) NOT NULL,
	[modulo_sistema] [nvarchar](100) NULL,
	[prioridad] [nvarchar](50) NULL,
	[fecha_contacto] [datetime] NULL,
	[estado] [nvarchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[id_contacto] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Diagnosticos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Diagnosticos](
	[id_diagnostico] [int] IDENTITY(1,1) NOT NULL,
	[id_cita] [int] NOT NULL,
	[id_paciente] [int] NOT NULL,
	[id_doctor] [int] NOT NULL,
	[id_tratamiento] [int] NOT NULL,
	[comentario] [text] NULL,
	[costo] [decimal](10, 2) NULL,
	[imagen] [varchar](255) NULL,
	[fecha_diagnostico] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_diagnostico] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Doctores]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Doctores](
	[id_doctor] [int] IDENTITY(1,1) NOT NULL,
	[id_rol] [int] NOT NULL,
	[nombre] [varchar](255) NOT NULL,
	[email] [varchar](255) NOT NULL,
	[telefono] [varchar](20) NULL,
	[especialidad] [varchar](100) NULL,
	[activo] [bit] NULL,
	[password_hash] [nvarchar](255) NULL,
PRIMARY KEY CLUSTERED 
(
	[id_doctor] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Pacientes]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Pacientes](
	[id_paciente] [int] IDENTITY(1,1) NOT NULL,
	[id_rol] [int] NOT NULL,
	[nombre] [varchar](255) NOT NULL,
	[email] [varchar](255) NOT NULL,
	[telefono] [varchar](20) NULL,
	[fecha_nacimiento] [date] NULL,
	[direccion] [text] NULL,
	[activo] [bit] NULL,
	[password_hash] [nvarchar](255) NULL,
PRIMARY KEY CLUSTERED 
(
	[id_paciente] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PasswordResetTokens]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PasswordResetTokens](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Email] [nvarchar](255) NOT NULL,
	[Token] [nvarchar](500) NOT NULL,
	[ExpiryDate] [datetime2](7) NOT NULL,
	[Used] [bit] NOT NULL,
	[CreatedDate] [datetime2](7) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[RecuperacionPassword]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[RecuperacionPassword](
	[id_recuperacion] [int] IDENTITY(1,1) NOT NULL,
	[email] [nvarchar](255) NOT NULL,
	[token] [nvarchar](100) NOT NULL,
	[fecha_creacion] [datetime] NULL,
	[fecha_expiracion] [datetime] NOT NULL,
	[utilizado] [bit] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_recuperacion] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Roles]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Roles](
	[id_rol] [int] IDENTITY(1,1) NOT NULL,
	[nombre_rol] [varchar](50) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_rol] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Tratamientos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Tratamientos](
	[id_tratamiento] [int] IDENTITY(1,1) NOT NULL,
	[nombre_tratamiento] [varchar](255) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_tratamiento] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[VersionInfo]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[VersionInfo](
	[id_version] [int] IDENTITY(1,1) NOT NULL,
	[numero_version] [nvarchar](50) NOT NULL,
	[nombre_version] [nvarchar](100) NOT NULL,
	[fecha_lanzamiento] [date] NOT NULL,
	[tipo_version] [nvarchar](50) NULL,
	[cambios] [nvarchar](max) NULL,
	[caracteristicas] [nvarchar](max) NULL,
	[correcciones] [nvarchar](max) NULL,
	[es_version_actual] [bit] NULL,
	[requisitos_sistema] [nvarchar](max) NULL,
	[notas_instalacion] [nvarchar](max) NULL,
	[fecha_creacion] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_version] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
ALTER TABLE [dbo].[AyudaFAQ] ADD  DEFAULT ((0)) FOR [orden]
GO
ALTER TABLE [dbo].[AyudaFAQ] ADD  DEFAULT ((1)) FOR [es_activo]
GO
ALTER TABLE [dbo].[AyudaFAQ] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
GO
ALTER TABLE [dbo].[BitacoraMovimientos] ADD  DEFAULT (getdate()) FOR [fecha_movimiento]
GO
ALTER TABLE [dbo].[Citas] ADD  DEFAULT ('programada') FOR [estado]
GO
ALTER TABLE [dbo].[ContactoSoporte] ADD  DEFAULT ('Media') FOR [prioridad]
GO
ALTER TABLE [dbo].[ContactoSoporte] ADD  DEFAULT (getdate()) FOR [fecha_contacto]
GO
ALTER TABLE [dbo].[ContactoSoporte] ADD  DEFAULT ('Pendiente') FOR [estado]
GO
ALTER TABLE [dbo].[Diagnosticos] ADD  DEFAULT (getdate()) FOR [fecha_diagnostico]
GO
ALTER TABLE [dbo].[Doctores] ADD  DEFAULT ((1)) FOR [activo]
GO
ALTER TABLE [dbo].[Pacientes] ADD  DEFAULT ((1)) FOR [activo]
GO
ALTER TABLE [dbo].[PasswordResetTokens] ADD  DEFAULT ((0)) FOR [Used]
GO
ALTER TABLE [dbo].[PasswordResetTokens] ADD  DEFAULT (getutcdate()) FOR [CreatedDate]
GO
ALTER TABLE [dbo].[RecuperacionPassword] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
GO
ALTER TABLE [dbo].[RecuperacionPassword] ADD  DEFAULT ((0)) FOR [utilizado]
GO
ALTER TABLE [dbo].[VersionInfo] ADD  DEFAULT ('Estable') FOR [tipo_version]
GO
ALTER TABLE [dbo].[VersionInfo] ADD  DEFAULT ((0)) FOR [es_version_actual]
GO
ALTER TABLE [dbo].[VersionInfo] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
GO
ALTER TABLE [dbo].[Citas]  WITH CHECK ADD FOREIGN KEY([id_doctor])
REFERENCES [dbo].[Doctores] ([id_doctor])
GO
ALTER TABLE [dbo].[Citas]  WITH CHECK ADD FOREIGN KEY([id_paciente])
REFERENCES [dbo].[Pacientes] ([id_paciente])
GO
ALTER TABLE [dbo].[Diagnosticos]  WITH CHECK ADD FOREIGN KEY([id_cita])
REFERENCES [dbo].[Citas] ([id_cita])
GO
ALTER TABLE [dbo].[Diagnosticos]  WITH CHECK ADD FOREIGN KEY([id_doctor])
REFERENCES [dbo].[Doctores] ([id_doctor])
GO
ALTER TABLE [dbo].[Diagnosticos]  WITH CHECK ADD FOREIGN KEY([id_paciente])
REFERENCES [dbo].[Pacientes] ([id_paciente])
GO
ALTER TABLE [dbo].[Diagnosticos]  WITH CHECK ADD FOREIGN KEY([id_tratamiento])
REFERENCES [dbo].[Tratamientos] ([id_tratamiento])
GO
ALTER TABLE [dbo].[Doctores]  WITH CHECK ADD FOREIGN KEY([id_rol])
REFERENCES [dbo].[Roles] ([id_rol])
GO
ALTER TABLE [dbo].[Pacientes]  WITH CHECK ADD FOREIGN KEY([id_rol])
REFERENCES [dbo].[Roles] ([id_rol])
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_cita]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA ACTUALIZAR CITA
-- =============================================
CREATE PROCEDURE [dbo].[sp_actualizar_cita]
    @p_cita_id INT,
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_motivo TEXT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si la cita existe
        IF EXISTS (SELECT 1 FROM Citas WHERE id_cita = @p_cita_id)
        BEGIN
            -- Verificar que el paciente y doctor existan y estén activos
            IF EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_id_paciente AND activo = 1)
               AND EXISTS (SELECT 1 FROM Doctores WHERE id_doctor = @p_id_doctor AND activo = 1)
            BEGIN
                -- Verificar que no haya conflicto de horario para el doctor (excluyendo la cita actual)
                IF NOT EXISTS (
                    SELECT 1 FROM Citas 
                    WHERE id_doctor = @p_id_doctor 
                    AND fecha_hora = @p_fecha_hora
                    AND id_cita <> @p_cita_id
                    AND estado NOT IN ('cancelada', 'completada')
                )
                BEGIN
                    UPDATE Citas 
                    SET id_paciente = @p_id_paciente,
                        id_doctor = @p_id_doctor,
                        fecha_hora = @p_fecha_hora,
                        motivo = @p_motivo,
                        estado = @p_estado
                    WHERE id_cita = @p_cita_id;
                    
                    SET @p_respuesta = 1; -- Éxito
                END
                ELSE
                BEGIN
                    SET @p_respuesta = 0; -- Conflicto de horario
                END
            END
            ELSE
            BEGIN
                SET @p_respuesta = -3; -- Paciente o doctor no existen o no están activos
            END
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Cita no encontrada
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_diagnostico]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_actualizar_diagnostico]
    @p_id_diagnostico INT,
    @p_id_cita INT,
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_id_tratamiento INT = NULL,
    @p_comentario NVARCHAR(MAX) = NULL,
    @p_costo DECIMAL(10,2) = NULL,
    @p_imagen NVARCHAR(1000) = NULL,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        BEGIN TRANSACTION;

        -- Verificar que el diagnóstico existe
        IF NOT EXISTS (SELECT 1 FROM Diagnosticos WHERE id_diagnostico = @p_id_diagnostico)
        BEGIN
            SET @p_respuesta = 0; -- No se encontró el diagnóstico
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Verificar que la cita existe (CORRECCIÓN: usar Citas en lugar de cita)
        IF NOT EXISTS (SELECT 1 FROM Citas WHERE id_cita = @p_id_cita)
        BEGIN
            SET @p_respuesta = -1; -- Cita no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Verificar que el paciente existe
        IF NOT EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_id_paciente)
        BEGIN
            SET @p_respuesta = -2; -- Paciente no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Verificar que el doctor existe
        IF NOT EXISTS (SELECT 1 FROM Doctores WHERE id_doctor = @p_id_doctor)
        BEGIN
            SET @p_respuesta = -3; -- Doctor no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Verificar que el tratamiento existe (si se proporciona)
        IF @p_id_tratamiento IS NOT NULL 
           AND NOT EXISTS (SELECT 1 FROM Tratamientos WHERE id_tratamiento = @p_id_tratamiento)
        BEGIN
            SET @p_respuesta = -4; -- Tratamiento no existe
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Actualizar el diagnóstico
        UPDATE Diagnosticos 
        SET 
            id_cita = @p_id_cita,
            id_paciente = @p_id_paciente,
            id_doctor = @p_id_doctor,
            id_tratamiento = @p_id_tratamiento,
            comentario = @p_comentario,
            costo = @p_costo,
            imagen = @p_imagen,
            fecha_diagnostico = GETDATE()
        WHERE id_diagnostico = @p_id_diagnostico;
        
        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
            
        SET @p_respuesta = -99; -- Error general
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_doctor]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA ACTUALIZAR DOCTOR
-- =============================================
CREATE PROCEDURE [dbo].[sp_actualizar_doctor]
    @p_doctor_id INT,
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_especialidad VARCHAR(100),
    @p_activo BIT,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el doctor existe
        IF EXISTS (SELECT 1 FROM Doctores WHERE id_doctor = @p_doctor_id)
        BEGIN
            -- Verificar que el nuevo email no exista en otro doctor
            IF NOT EXISTS (SELECT 1 FROM Doctores WHERE email = @p_email AND id_doctor <> @p_doctor_id)
            BEGIN
                UPDATE Doctores 
                SET id_rol = @p_id_rol,
                    nombre = @p_nombre,
                    email = @p_email,
                    telefono = @p_telefono,
                    especialidad = @p_especialidad,
                    activo = @p_activo
                WHERE id_doctor = @p_doctor_id;
                
                SET @p_respuesta = 1; -- Éxito
            END
            ELSE
            BEGIN
                SET @p_respuesta = 0; -- Email ya existe en otro doctor
            END
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Doctor no encontrado
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_paciente]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA ACTUALIZAR PACIENTE
-- =============================================
CREATE PROCEDURE [dbo].[sp_actualizar_paciente]
    @p_paciente_id INT,
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_activo BIT,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el paciente existe
        IF EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_paciente_id)
        BEGIN
            -- Verificar que el nuevo email no exista en otro paciente
            IF NOT EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email AND id_paciente <> @p_paciente_id)
            BEGIN
                UPDATE Pacientes 
                SET id_rol = @p_id_rol,
                    nombre = @p_nombre,
                    email = @p_email,
                    telefono = @p_telefono,
                    fecha_nacimiento = @p_fecha_nacimiento,
                    direccion = @p_direccion,
                    activo = @p_activo
                WHERE id_paciente = @p_paciente_id;
                
                SET @p_respuesta = 1; -- Éxito
            END
            ELSE
            BEGIN
                SET @p_respuesta = 0; -- Email ya existe en otro paciente
            END
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Paciente no encontrado
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_password]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Crear el stored procedure corregido
CREATE PROCEDURE [dbo].[sp_actualizar_password]
    @p_email VARCHAR(255),
    @p_tipo_usuario VARCHAR(10), -- '1' para Doctor, '2' para Paciente
    @p_nuevo_password_hash NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @resultado INT = 0;
    
    BEGIN TRY
        BEGIN TRANSACTION;

        IF @p_tipo_usuario = '1' -- Doctor
        BEGIN
            UPDATE Doctores 
            SET password_hash = @p_nuevo_password_hash
            WHERE email = @p_email;
            
            IF @@ROWCOUNT > 0
                SET @resultado = 1; -- Actualización exitosa
            ELSE
                SET @resultado = 0; -- No se encontró el usuario
        END
        ELSE IF @p_tipo_usuario = '2' -- Paciente
        BEGIN
            UPDATE Pacientes 
            SET password_hash = @p_nuevo_password_hash
            WHERE email = @p_email;
            
            IF @@ROWCOUNT > 0
                SET @resultado = 1; -- Actualización exitosa
            ELSE
                SET @resultado = 0; -- No se encontró el usuario
        END
        ELSE
        BEGIN
            SET @resultado = -1; -- Tipo de usuario no válido
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
            
        SET @resultado = -2; -- Error en la actualización
        
        -- Registrar el error (opcional)
        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
        DECLARE @ErrorState INT = ERROR_STATE();
        
        -- Puedes comentar la siguiente línea si no quieres ver los errores
        RAISERROR (@ErrorMessage, @ErrorSeverity, @ErrorState);
    END CATCH
    
    RETURN @resultado;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_rol]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA ACTUALIZAR ROL
-- =============================================
CREATE PROCEDURE [dbo].[sp_actualizar_rol]
    @p_rol_id INT,
    @p_nombre VARCHAR(50),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el rol existe
        IF EXISTS (SELECT 1 FROM Roles WHERE id_rol = @p_rol_id)
        BEGIN
            -- Verificar que el nuevo nombre no exista en otro rol
            IF NOT EXISTS (SELECT 1 FROM Roles WHERE nombre_rol = @p_nombre AND id_rol <> @p_rol_id)
            BEGIN
                UPDATE Roles 
                SET nombre_rol = @p_nombre
                WHERE id_rol = @p_rol_id;
                
                SET @p_respuesta = 1; -- Éxito
            END
            ELSE
            BEGIN
                SET @p_respuesta = 0; -- Nombre ya existe en otro rol
            END
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Rol no encontrado
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_actualizar_tratamiento]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA ACTUALIZAR TRATAMIENTO
-- =============================================
CREATE PROCEDURE [dbo].[sp_actualizar_tratamiento]
    @p_tratamiento_id INT,
    @p_nombre VARCHAR(255),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el tratamiento existe
        IF EXISTS (SELECT 1 FROM Tratamientos WHERE id_tratamiento = @p_tratamiento_id)
        BEGIN
            -- Verificar que el nuevo nombre no exista en otro tratamiento
            IF NOT EXISTS (SELECT 1 FROM Tratamientos WHERE nombre_tratamiento = @p_nombre AND id_tratamiento <> @p_tratamiento_id)
            BEGIN
                UPDATE Tratamientos 
                SET nombre_tratamiento = @p_nombre
                WHERE id_tratamiento = @p_tratamiento_id;
                
                SET @p_respuesta = 1; -- Éxito
            END
            ELSE
            BEGIN
                SET @p_respuesta = 0; -- Nombre ya existe en otro tratamiento
            END
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Tratamiento no encontrado
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_autenticar_usuario]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_autenticar_usuario]
    @p_email VARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id, 
        nombre, 
        email, 
        Tipo, 
        activo, 
        password_hash
    FROM (
        SELECT 
            id_doctor AS Id, 
            nombre, 
            email, 
            'Doctor' AS Tipo, 
            activo, 
            password_hash
        FROM Doctores 
        WHERE email = @p_email AND activo = 1
        UNION ALL
        SELECT 
            id_paciente AS Id, 
            nombre, 
            email, 
            'Paciente' AS Tipo, 
            activo, 
            password_hash
        FROM Pacientes 
        WHERE email = @p_email AND activo = 1
    ) AS Usuarios
END
GO
/****** Object:  StoredProcedure [dbo].[sp_buscar_doctores_por_nombre]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA BUSCAR DOCTORES POR NOMBRE
-- =============================================
CREATE PROCEDURE [dbo].[sp_buscar_doctores_por_nombre]
    @p_busqueda VARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_doctor AS doctor_id,
        d.id_rol AS rol_id,
        d.nombre AS nombre,
        d.email AS email,
        d.telefono AS telefono,
        d.especialidad AS especialidad,
        d.activo AS activo,
        r.nombre_rol AS rol_nombre
    FROM Doctores d
    INNER JOIN Roles r ON d.id_rol = r.id_rol
    WHERE d.nombre LIKE '%' + @p_busqueda + '%'
    ORDER BY d.nombre;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_buscar_en_faq]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- SP para buscar en FAQs
CREATE PROCEDURE [dbo].[sp_buscar_en_faq]
    @termino_busqueda NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_faq,
        pregunta,
        respuesta,
        categoria,
        orden,
        es_activo,
        fecha_creacion
    FROM AyudaFAQ
    WHERE es_activo = 1 
      AND (pregunta LIKE '%' + @termino_busqueda + '%' 
           OR respuesta LIKE '%' + @termino_busqueda + '%'
           OR categoria LIKE '%' + @termino_busqueda + '%')
    ORDER BY categoria, orden;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_buscar_pacientes_por_nombre]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA BUSCAR PACIENTES POR NOMBRE
-- =============================================
CREATE PROCEDURE [dbo].[sp_buscar_pacientes_por_nombre]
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
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    WHERE p.nombre LIKE '%' + @p_busqueda + '%'
    ORDER BY p.nombre;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_cambiar_estado_cita]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA CAMBIAR ESTADO DE CITA
-- =============================================
CREATE PROCEDURE [dbo].[sp_cambiar_estado_cita]
    @p_cita_id INT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si la cita existe
        IF EXISTS (SELECT 1 FROM Citas WHERE id_cita = @p_cita_id)
        BEGIN
            UPDATE Citas 
            SET estado = @p_estado
            WHERE id_cita = @p_cita_id;
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Cita no encontrada
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_cambiar_estado_doctor]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA CAMBIAR ESTADO DE DOCTOR (ACTIVAR/DESACTIVAR)
-- =============================================
CREATE PROCEDURE [dbo].[sp_cambiar_estado_doctor]
    @p_doctor_id INT,
    @p_activo BIT,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el doctor existe
        IF EXISTS (SELECT 1 FROM Doctores WHERE id_doctor = @p_doctor_id)
        BEGIN
            UPDATE Doctores 
            SET activo = @p_activo
            WHERE id_doctor = @p_doctor_id;
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Doctor no encontrado
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_cambiar_estado_paciente]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA CAMBIAR ESTADO DE PACIENTE (ACTIVAR/DESACTIVAR)
-- =============================================
CREATE PROCEDURE [dbo].[sp_cambiar_estado_paciente]
    @p_paciente_id INT,
    @p_activo BIT,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el paciente existe
        IF EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_paciente_id)
        BEGIN
            UPDATE Pacientes 
            SET activo = @p_activo
            WHERE id_paciente = @p_paciente_id;
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Paciente no encontrado
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_cita]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA GUARDAR NUEVA CITA
-- =============================================
CREATE PROCEDURE [dbo].[sp_guardar_cita]
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_motivo TEXT,
    @p_estado VARCHAR(20),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar que el paciente y doctor existan y estén activos
        IF EXISTS (SELECT 1 FROM Pacientes WHERE id_paciente = @p_id_paciente AND activo = 1)
           AND EXISTS (SELECT 1 FROM Doctores WHERE id_doctor = @p_id_doctor AND activo = 1)
        BEGIN
            -- Verificar que no haya conflicto de horario para el doctor
            IF NOT EXISTS (
                SELECT 1 FROM Citas 
                WHERE id_doctor = @p_id_doctor 
                AND fecha_hora = @p_fecha_hora
                AND estado NOT IN ('cancelada', 'completada')
            )
            BEGIN
                INSERT INTO Citas (id_paciente, id_doctor, fecha_hora, motivo, estado)
                VALUES (@p_id_paciente, @p_id_doctor, @p_fecha_hora, @p_motivo, @p_estado);
                
                SET @p_respuesta = 1; -- Éxito
            END
            ELSE
            BEGIN
                SET @p_respuesta = 0; -- Conflicto de horario
            END
        END
        ELSE
        BEGIN
            SET @p_respuesta = -2; -- Paciente o doctor no existen o no están activos
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_contacto_soporte]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- SP para guardar contacto de soporte
CREATE PROCEDURE [dbo].[sp_guardar_contacto_soporte]
    @nombre NVARCHAR(255),
    @email NVARCHAR(255),
    @asunto NVARCHAR(255),
    @mensaje NVARCHAR(MAX),
    @modulo_sistema NVARCHAR(100) = NULL,
    @prioridad NVARCHAR(50) = 'Media',
    @respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        INSERT INTO ContactoSoporte (
            nombre, email, asunto, mensaje, 
            modulo_sistema, prioridad, fecha_contacto, estado
        ) VALUES (
            @nombre, @email, @asunto, @mensaje,
            @modulo_sistema, @prioridad, GETDATE(), 'Pendiente'
        );
        
        SET @respuesta = 1; -- Éxito
    END TRY
    BEGIN CATCH
        SET @respuesta = 0; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_diagnostico]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_guardar_diagnostico]
    @p_id_cita INT,
    @p_id_paciente INT,
    @p_id_doctor INT,
    @p_id_tratamiento INT = NULL,
    @p_comentario NVARCHAR(MAX) = NULL,
    @p_costo DECIMAL(10,2) = NULL,
    @p_imagen NVARCHAR(1000) = NULL,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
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
        
        -- Insertar el diagnóstico
        INSERT INTO Diagnosticos (
            id_cita, 
            id_paciente, 
            id_doctor, 
            id_tratamiento, 
            comentario, 
            costo, 
            imagen, 
            fecha_diagnostico
        ) VALUES (
            @p_id_cita,
            @p_id_paciente,
            @p_id_doctor,
            @p_id_tratamiento,
            @p_comentario,
            @p_costo,
            @p_imagen,
            GETDATE()
        );
        
        SET @p_respuesta = 1; -- Éxito
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
            
        SET @p_respuesta = -99; -- Error general
        
        -- Registrar el error de manera más detallada
        DECLARE @ErrorMsg NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorNumber INT = ERROR_NUMBER();
        DECLARE @ErrorLine INT = ERROR_LINE();
        
        -- Insertar en una tabla de logs si existe
        IF OBJECT_ID('ErrorLogs', 'U') IS NOT NULL
        BEGIN
            INSERT INTO ErrorLogs (ErrorMessage, ErrorNumber, ErrorLine, ErrorDate) 
            VALUES (@ErrorMsg, @ErrorNumber, @ErrorLine, GETDATE());
        END
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_doctor]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA GUARDAR NUEVO DOCTOR
-- =============================================
CREATE PROCEDURE [dbo].[sp_guardar_doctor]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_especialidad VARCHAR(100),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el email ya existe
        IF NOT EXISTS (SELECT 1 FROM Doctores WHERE email = @p_email)
        BEGIN
            INSERT INTO Doctores (id_rol, nombre, email, telefono, especialidad, activo)
            VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_especialidad, 1);
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_paciente]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA GUARDAR NUEVO PACIENTE
-- =============================================
CREATE PROCEDURE [dbo].[sp_guardar_paciente]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el email ya existe
        IF NOT EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email)
        BEGIN
            INSERT INTO Pacientes (id_rol, nombre, email, telefono, fecha_nacimiento, direccion, activo)
            VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_fecha_nacimiento, @p_direccion, 1);
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_rol]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA GUARDAR NUEVO ROL
-- =============================================
CREATE PROCEDURE [dbo].[sp_guardar_rol]
    @p_nombre VARCHAR(50),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el rol ya existe
        IF NOT EXISTS (SELECT 1 FROM Roles WHERE nombre_rol = @p_nombre)
        BEGIN
            INSERT INTO Roles (nombre_rol)
            VALUES (@p_nombre);
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = 0; -- Rol ya existe
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_token_recuperacion]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_guardar_token_recuperacion]
    @p_email VARCHAR(255),
    @p_token NVARCHAR(100),
    @p_expiracion_horas INT = 1
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Eliminar tokens antiguos para este email
    DELETE FROM RecuperacionPassword 
    WHERE email = @p_email OR fecha_expiracion < GETDATE();
    
    -- Insertar nuevo token
    INSERT INTO RecuperacionPassword (email, token, fecha_expiracion)
    VALUES (@p_email, @p_token, DATEADD(HOUR, @p_expiracion_horas, GETDATE()));
END
GO
/****** Object:  StoredProcedure [dbo].[sp_guardar_tratamiento]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA GUARDAR NUEVO TRATAMIENTO
-- =============================================
CREATE PROCEDURE [dbo].[sp_guardar_tratamiento]
    @p_nombre VARCHAR(255),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Verificar si el tratamiento ya existe
        IF NOT EXISTS (SELECT 1 FROM Tratamientos WHERE nombre_tratamiento = @p_nombre)
        BEGIN
            INSERT INTO Tratamientos (nombre_tratamiento)
            VALUES (@p_nombre);
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = 0; -- Tratamiento ya existe
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_bitacora_completa]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE PROCEDURE [dbo].[sp_listar_bitacora_completa]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_bitacora,
        fecha_movimiento,
        tipoOperacion,
        nombre_tabla,
        id_registro_afectado,
        detalle
    FROM BitacoraMovimientos
    ORDER BY fecha_movimiento DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_bitacora_por_fechas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE PROCEDURE [dbo].[sp_listar_bitacora_por_fechas]
    @fecha_inicio DATETIME,
    @fecha_fin DATETIME
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_bitacora,
        fecha_movimiento,
        tipoOperacion,
        nombre_tabla,
        id_registro_afectado,
        detalle
    FROM BitacoraMovimientos
    WHERE fecha_movimiento BETWEEN @fecha_inicio AND DATEADD(DAY, 1, @fecha_fin)
    ORDER BY fecha_movimiento DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_bitacora_por_operacion]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE PROCEDURE [dbo].[sp_listar_bitacora_por_operacion]
    @tipo_operacion VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_bitacora,
        fecha_movimiento,
        tipoOperacion,
        nombre_tabla,
        id_registro_afectado,
        detalle
    FROM BitacoraMovimientos
    WHERE tipoOperacion = @tipo_operacion
    ORDER BY fecha_movimiento DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_bitacora_por_tabla]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE PROCEDURE [dbo].[sp_listar_bitacora_por_tabla]
    @nombre_tabla VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_bitacora,
        fecha_movimiento,
        tipoOperacion,
        nombre_tabla,
        id_registro_afectado,
        detalle
    FROM BitacoraMovimientos
    WHERE nombre_tabla = @nombre_tabla
    ORDER BY fecha_movimiento DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_citas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA LISTAR TODAS LAS CITAS
-- =============================================
CREATE PROCEDURE [dbo].[sp_listar_citas]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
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
/****** Object:  StoredProcedure [dbo].[sp_listar_diagnosticos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_listar_diagnosticos]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        d.id_diagnostico,
        d.id_cita,
        d.id_paciente,
        d.id_doctor,
        d.id_tratamiento,
        d.comentario,
        d.costo,
        d.imagen,
        d.fecha_diagnostico,
        p.nombre AS paciente_nombre,
        doc.nombre AS doctor_nombre,
        doc.especialidad AS doctor_especialidad,
        t.nombre_tratamiento AS tratamiento_nombre,  -- CORREGIDO: nombre -> nombre_tratamiento
        c.fecha_hora AS cita_fecha,
        c.motivo AS cita_motivo
    FROM Diagnosticos d
    INNER JOIN Pacientes p ON d.id_paciente = p.id_paciente
    INNER JOIN Doctores doc ON d.id_doctor = doc.id_doctor
    INNER JOIN Citas c ON d.id_cita = c.id_cita
    LEFT JOIN Tratamientos t ON d.id_tratamiento = t.id_tratamiento
    ORDER BY d.fecha_diagnostico DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_doctores]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA LISTAR TODOS LOS DOCTORES
-- =============================================
CREATE PROCEDURE [dbo].[sp_listar_doctores]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_doctor AS doctor_id,
        d.id_rol AS rol_id,
        d.nombre AS nombre,
        d.email AS email,
        d.telefono AS telefono,
        d.especialidad AS especialidad,
        d.activo AS activo,
        r.nombre_rol AS rol_nombre
    FROM Doctores d
    INNER JOIN Roles r ON d.id_rol = r.id_rol
    ORDER BY d.nombre;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_faq_activas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
-- SP para listar FAQs activas
CREATE PROCEDURE [dbo].[sp_listar_faq_activas]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_faq,
        pregunta,
        respuesta,
        categoria,
        orden,
        es_activo,
        fecha_creacion
    FROM AyudaFAQ
    WHERE es_activo = 1
    ORDER BY categoria, orden, pregunta;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_faq_por_categoria]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- SP para FAQs por categoría
CREATE PROCEDURE [dbo].[sp_listar_faq_por_categoria]
    @categoria VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_faq,
        pregunta,
        respuesta,
        categoria,
        orden,
        es_activo,
        fecha_creacion
    FROM AyudaFAQ
    WHERE es_activo = 1 AND categoria = @categoria
    ORDER BY orden, pregunta;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_pacientes]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA LISTAR TODOS LOS PACIENTES
-- =============================================
CREATE PROCEDURE [dbo].[sp_listar_pacientes]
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
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    ORDER BY p.nombre;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_rol]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA LISTAR TODOS LOS ROLES
-- =============================================
CREATE PROCEDURE [dbo].[sp_listar_rol]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        id_rol AS rol_id,
        nombre_rol AS nombre
    FROM Roles
    ORDER BY nombre_rol;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_todas_versiones]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- SP para listar todas las versiones
CREATE PROCEDURE [dbo].[sp_listar_todas_versiones]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_version,
        numero_version,
        nombre_version,
        fecha_lanzamiento,
        tipo_version,
        cambios,
        caracteristicas,
        correcciones,
        es_version_actual,
        requisitos_sistema,
        notas_instalacion,
        fecha_creacion
    FROM VersionInfo
    ORDER BY fecha_lanzamiento DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_listar_tratamientos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
-- SP PARA LISTAR TODOS LOS TRATAMIENTOS
-- =============================================
CREATE PROCEDURE [dbo].[sp_listar_tratamientos]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        id_tratamiento AS tratamiento_id,
        nombre_tratamiento AS nombre
    FROM Tratamientos
    ORDER BY nombre_tratamiento;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_cita_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA OBTENER CITA POR ID
-- =============================================
CREATE PROCEDURE [dbo].[sp_obtener_cita_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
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
/****** Object:  StoredProcedure [dbo].[sp_obtener_citas_completadas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_citas_completadas]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora,
        c.motivo,
        p.nombre AS paciente_nombre,
        doc.nombre AS doctor_nombre
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores doc ON c.id_doctor = doc.id_doctor
    WHERE c.estado = 'completada'
    ORDER BY c.fecha_hora DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_citas_por_doctor]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Crear el procedimiento para obtener citas por doctor
CREATE PROCEDURE [dbo].[sp_obtener_citas_por_doctor]
    @p_doctor_id INT
AS
BEGIN
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora,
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
/****** Object:  StoredProcedure [dbo].[sp_obtener_citas_por_estado]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_citas_por_estado]
    @p_estado VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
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
/****** Object:  StoredProcedure [dbo].[sp_obtener_citas_por_fecha]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA OBTENER CITAS POR FECHA
-- =============================================
CREATE PROCEDURE [dbo].[sp_obtener_citas_por_fecha]
    @p_fecha DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,
        c.id_doctor AS doctor_id,
        c.fecha_hora AS fecha_hora,
        c.motivo AS motivo,
        c.estado AS estado,
        p.nombre AS paciente_nombre,
        d.nombre AS doctor_nombre,
        d.especialidad AS doctor_especialidad
    FROM Citas c
    INNER JOIN Pacientes p ON c.id_paciente = p.id_paciente
    INNER JOIN Doctores d ON c.id_doctor = d.id_doctor
    WHERE CAST(c.fecha_hora AS DATE) = @p_fecha
    ORDER BY c.fecha_hora;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_citas_por_paciente]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Crear el procedimiento con nombres de columnas correctos
CREATE PROCEDURE [dbo].[sp_obtener_citas_por_paciente]
    @p_paciente_id INT
AS
BEGIN
    SELECT 
        c.id_cita AS cita_id,
        c.id_paciente AS paciente_id,  
        c.id_doctor AS doctor_id,     
        c.fecha_hora,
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
/****** Object:  StoredProcedure [dbo].[sp_obtener_citas_por_rango_fechas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_citas_por_rango_fechas]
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
/****** Object:  StoredProcedure [dbo].[sp_obtener_diagnostico_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_diagnostico_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_diagnostico,
        d.id_cita,
        d.id_paciente,
        d.id_doctor,
        d.id_tratamiento,
        d.comentario,
        d.costo,
        d.imagen,
        d.fecha_diagnostico,
        p.nombre AS paciente_nombre,
        doc.nombre AS doctor_nombre,
        doc.especialidad AS doctor_especialidad,
        t.nombre_tratamiento AS tratamiento_nombre,
        c.fecha_hora AS cita_fecha,
        c.motivo AS cita_motivo
    FROM Diagnosticos d  -- CORREGIDO: diagnostico -> Diagnosticos
    INNER JOIN Pacientes p ON d.id_paciente = p.id_paciente
    INNER JOIN Doctores doc ON d.id_doctor = doc.id_doctor
    INNER JOIN Citas c ON d.id_cita = c.id_cita
    LEFT JOIN Tratamientos t ON d.id_tratamiento = t.id_tratamiento
    WHERE d.id_diagnostico = @Id;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_diagnosticos_por_nombre_paciente]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_diagnosticos_por_nombre_paciente]
    @NombrePaciente VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_diagnostico,
        d.id_cita,
        d.id_paciente,
        d.id_doctor,
        d.id_tratamiento,
        d.comentario,
        d.costo,
        d.imagen,
        d.fecha_diagnostico,
        p.nombre AS paciente_nombre,
        doc.nombre AS doctor_nombre,
        doc.especialidad AS doctor_especialidad,
        t.nombre_tratamiento AS tratamiento_nombre,
        c.fecha_hora AS cita_fecha,
        c.motivo AS cita_motivo
    FROM Diagnosticos d
    INNER JOIN Pacientes p ON d.id_paciente = p.id_paciente
    INNER JOIN Doctores doc ON d.id_doctor = doc.id_doctor
    INNER JOIN Citas c ON d.id_cita = c.id_cita
    LEFT JOIN Tratamientos t ON d.id_tratamiento = t.id_tratamiento
    WHERE p.nombre LIKE '%' + @NombrePaciente + '%'
    ORDER BY d.fecha_diagnostico DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_diagnosticos_por_paciente]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_diagnosticos_por_paciente]
    @p_id_paciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_diagnostico,
        d.id_cita,
        d.id_paciente,
        d.id_doctor,
        d.id_tratamiento,
        d.comentario,
        d.costo,
        d.imagen,
        d.fecha_diagnostico,
        p.nombre AS paciente_nombre,
        doc.nombre AS doctor_nombre,
        doc.especialidad AS doctor_especialidad,
        t.nombre_tratamiento AS tratamiento_nombre,
        c.fecha_hora AS cita_fecha,
        c.motivo AS cita_motivo
    FROM Diagnosticos d  -- CORREGIDO: diagnostico -> Diagnosticos
    INNER JOIN Pacientes p ON d.id_paciente = p.id_paciente
    INNER JOIN Doctores doc ON d.id_doctor = doc.id_doctor
    INNER JOIN Citas c ON d.id_cita = c.id_cita
    LEFT JOIN Tratamientos t ON d.id_tratamiento = t.id_tratamiento
    WHERE d.id_paciente = @p_id_paciente
    ORDER BY d.fecha_diagnostico DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_diagnosticos_por_rango_fechas]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_diagnosticos_por_rango_fechas]
    @p_fecha_inicio DATE,
    @p_fecha_fin DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_diagnostico,
        d.id_cita,
        d.id_paciente,
        d.id_doctor,
        d.id_tratamiento,
        d.comentario,
        d.costo,
        d.imagen,
        d.fecha_diagnostico,
        p.nombre AS paciente_nombre,
        doc.nombre AS doctor_nombre,
        doc.especialidad AS doctor_especialidad,
        t.nombre_tratamiento AS tratamiento_nombre,
        c.fecha_hora AS cita_fecha,
        c.motivo AS cita_motivo
    FROM Diagnosticos d
    INNER JOIN Pacientes p ON d.id_paciente = p.id_paciente
    INNER JOIN Doctores doc ON d.id_doctor = doc.id_doctor
    INNER JOIN Citas c ON d.id_cita = c.id_cita
    LEFT JOIN Tratamientos t ON d.id_tratamiento = t.id_tratamiento
    WHERE d.fecha_diagnostico BETWEEN @p_fecha_inicio AND @p_fecha_fin
    ORDER BY d.fecha_diagnostico DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_doctor_por_email]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE PROCEDURE [dbo].[sp_obtener_doctor_por_email]
    @Email NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_doctor AS doctor_id,
        d.id_rol AS rol_id,
        d.nombre AS nombre,
        d.email AS email,
        d.telefono AS telefono,
        d.especialidad AS especialidad,
        d.activo AS activo,
        r.nombre_rol AS rol_nombre
    FROM Doctores d
    INNER JOIN Roles r ON d.id_rol = r.id_rol
    WHERE d.email = @Email;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_doctor_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA OBTENER DOCTOR POR ID
-- =============================================
CREATE PROCEDURE [dbo].[sp_obtener_doctor_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        d.id_doctor AS doctor_id,
        d.id_rol AS rol_id,
        d.nombre AS nombre,
        d.email AS email,
        d.telefono AS telefono,
        d.especialidad AS especialidad,
        d.activo AS activo,
        r.nombre_rol AS rol_nombre
    FROM Doctores d
    INNER JOIN Roles r ON d.id_rol = r.id_rol
    WHERE d.id_doctor = @Id;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_doctores_activos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_doctores_activos]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_doctor AS doctor_id,
        nombre,
        email,
        telefono,
        especialidad
    FROM Doctores 
    ORDER BY nombre;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_paciente_por_email]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE PROCEDURE [dbo].[sp_obtener_paciente_por_email]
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
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    WHERE p.email = @Email;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_paciente_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA OBTENER PACIENTE POR ID
-- =============================================
CREATE PROCEDURE [dbo].[sp_obtener_paciente_por_id]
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
        r.nombre_rol AS rol_nombre
    FROM Pacientes p
    INNER JOIN Roles r ON p.id_rol = r.id_rol
    WHERE p.id_paciente = @Id;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_pacientes_activos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_pacientes_activos]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_paciente AS paciente_id,
        nombre,
        email,
        telefono
    FROM Pacientes 
    ORDER BY nombre;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_rol_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA OBTENER ROL POR ID
-- =============================================
CREATE PROCEDURE [dbo].[sp_obtener_rol_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        id_rol AS rol_id,
        nombre_rol AS nombre
    FROM Roles
    WHERE id_rol = @Id;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_tratamiento_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA OBTENER TRATAMIENTO POR ID
-- =============================================
CREATE PROCEDURE [dbo].[sp_obtener_tratamiento_por_id]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        id_tratamiento AS tratamiento_id,
        nombre_tratamiento AS nombre
    FROM Tratamientos
    WHERE id_tratamiento = @Id;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_tratamientos_activos]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   PROCEDURE [dbo].[sp_obtener_tratamientos_activos]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        id_tratamiento AS tratamiento_id,
        nombre_tratamiento AS nombre
    FROM Tratamientos
    ORDER BY nombre_tratamiento;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_version_actual]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
-- SP para obtener la versión actual
CREATE PROCEDURE [dbo].[sp_obtener_version_actual]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT TOP 1 
        id_version,
        numero_version,
        nombre_version,
        fecha_lanzamiento,
        tipo_version,
        cambios,
        caracteristicas,
        correcciones,
        es_version_actual,
        requisitos_sistema,
        notas_instalacion,
        fecha_creacion
    FROM VersionInfo
    WHERE es_version_actual = 1
    ORDER BY fecha_lanzamiento DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_obtener_version_por_id]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- SP para obtener versión por ID
CREATE PROCEDURE [dbo].[sp_obtener_version_por_id]
    @id_version INT
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        id_version,
        numero_version,
        nombre_version,
        fecha_lanzamiento,
        tipo_version,
        cambios,
        caracteristicas,
        correcciones,
        es_version_actual,
        requisitos_sistema,
        notas_instalacion,
        fecha_creacion
    FROM VersionInfo
    WHERE id_version = @id_version;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_registrar_doctor_con_password]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_registrar_doctor_con_password]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_especialidad VARCHAR(100),
    @p_password_hash NVARCHAR(255),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        IF NOT EXISTS (SELECT 1 FROM Doctores WHERE email = @p_email)
        BEGIN
            INSERT INTO Doctores (id_rol, nombre, email, telefono, especialidad, activo, password_hash)
            VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_especialidad, 1, @p_password_hash);
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_registrar_paciente_con_password]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_registrar_paciente_con_password]
    @p_id_rol INT,
    @p_nombre VARCHAR(255),
    @p_email VARCHAR(255),
    @p_telefono VARCHAR(20),
    @p_fecha_nacimiento DATE,
    @p_direccion TEXT,
    @p_password_hash NVARCHAR(255),
    @p_respuesta INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        
        IF NOT EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email)
        BEGIN
            INSERT INTO Pacientes (id_rol, nombre, email, telefono, fecha_nacimiento, direccion, activo, password_hash)
            VALUES (@p_id_rol, @p_nombre, @p_email, @p_telefono, @p_fecha_nacimiento, @p_direccion, 1, @p_password_hash);
            
            SET @p_respuesta = 1; -- Éxito
        END
        ELSE
        BEGIN
            SET @p_respuesta = 0; -- Email ya existe
        END
        
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        SET @p_respuesta = -1; -- Error
    END CATCH
END
GO
/****** Object:  StoredProcedure [dbo].[sp_verificar_disponibilidad_doctor]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA VERIFICAR DISPONIBILIDAD DE DOCTOR
-- =============================================
CREATE PROCEDURE [dbo].[sp_verificar_disponibilidad_doctor]
    @p_id_doctor INT,
    @p_fecha_hora DATETIME,
    @p_cita_id INT = NULL,  -- Para excluir la cita actual en actualizaciones
    @p_disponible BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    IF @p_cita_id IS NULL
    BEGIN
        IF EXISTS (
            SELECT 1 FROM Citas 
            WHERE id_doctor = @p_id_doctor 
            AND fecha_hora = @p_fecha_hora
            AND estado NOT IN ('cancelada', 'completada')
        )
            SET @p_disponible = 0; -- No disponible
        ELSE
            SET @p_disponible = 1; -- Disponible
    END
    ELSE
    BEGIN
        IF EXISTS (
            SELECT 1 FROM Citas 
            WHERE id_doctor = @p_id_doctor 
            AND fecha_hora = @p_fecha_hora
            AND id_cita <> @p_cita_id
            AND estado NOT IN ('cancelada', 'completada')
        )
            SET @p_disponible = 0; -- No disponible
        ELSE
            SET @p_disponible = 1; -- Disponible
    END
END
GO
/****** Object:  StoredProcedure [dbo].[sp_verificar_email_doctor_existe]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA VERIFICAR SI EMAIL DE DOCTOR EXISTE
-- =============================================
CREATE PROCEDURE [dbo].[sp_verificar_email_doctor_existe]
    @p_email VARCHAR(255),
    @p_doctor_id INT = NULL,  -- Para excluir el doctor actual en actualizaciones
    @p_existe BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF @p_doctor_id IS NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM Doctores WHERE email = @p_email)
            SET @p_existe = 1;
        ELSE
            SET @p_existe = 0;
    END
    ELSE
    BEGIN
        IF EXISTS (SELECT 1 FROM Doctores WHERE email = @p_email AND id_doctor <> @p_doctor_id)
            SET @p_existe = 1;
        ELSE
            SET @p_existe = 0;
    END
END
GO
/****** Object:  StoredProcedure [dbo].[sp_verificar_email_paciente_existe]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA VERIFICAR SI EMAIL DE PACIENTE EXISTE
-- =============================================
CREATE PROCEDURE [dbo].[sp_verificar_email_paciente_existe]
    @p_email VARCHAR(255),
    @p_paciente_id INT = NULL,  -- Para excluir el paciente actual en actualizaciones
    @p_existe BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF @p_paciente_id IS NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email)
            SET @p_existe = 1;
        ELSE
            SET @p_existe = 0;
    END
    ELSE
    BEGIN
        IF EXISTS (SELECT 1 FROM Pacientes WHERE email = @p_email AND id_paciente <> @p_paciente_id)
            SET @p_existe = 1;
        ELSE
            SET @p_existe = 0;
    END
END
GO
/****** Object:  StoredProcedure [dbo].[sp_verificar_rol_existe]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA VERIFICAR SI ROL EXISTE
-- =============================================
CREATE PROCEDURE [dbo].[sp_verificar_rol_existe]
    @p_nombre VARCHAR(50),
    @p_existe BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Roles WHERE nombre_rol = @p_nombre)
        SET @p_existe = 1;
    ELSE
        SET @p_existe = 0;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_verificar_token_recuperacion]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_verificar_token_recuperacion]
    @p_email VARCHAR(255),
    @p_token NVARCHAR(100),
    @p_valido BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    IF EXISTS (
        SELECT 1 FROM RecuperacionPassword 
        WHERE email = @p_email 
        AND token = @p_token 
        AND utilizado = 0 
        AND fecha_expiracion > GETDATE()
    )
    BEGIN
        SET @p_valido = 1;
        
        -- Marcar token como utilizado
        UPDATE RecuperacionPassword 
        SET utilizado = 1 
        WHERE email = @p_email AND token = @p_token;
    END
    ELSE
    BEGIN
        SET @p_valido = 0;
    END
END
GO
/****** Object:  StoredProcedure [dbo].[sp_verificar_tratamiento_existe]    Script Date: 1/12/2026 21:38:58 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- =============================================
-- SP PARA VERIFICAR SI TRATAMIENTO EXISTE
-- =============================================
CREATE PROCEDURE [dbo].[sp_verificar_tratamiento_existe]
    @p_nombre VARCHAR(255),
    @p_existe BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Tratamientos WHERE nombre_tratamiento = @p_nombre)
        SET @p_existe = 1;
    ELSE
        SET @p_existe = 0;
END
GO
