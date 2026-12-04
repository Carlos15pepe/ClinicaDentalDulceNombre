# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

ASP.NET Core 8 MVC web app (single project, no test project) for managing a dental clinic: patients, doctors, appointments (citas), diagnoses, treatments, roles, an audit log (bitácora), help/FAQ, and version info. All UI text, identifiers, and comments are in Spanish; keep new code consistent with that.

## Commands

```bash
dotnet restore
dotnet build
dotnet run                 # http://localhost:5237 and https://localhost:7237 (hardcoded in Program.cs via UseUrls; HTTP redirects to HTTPS)
dotnet test ClinicaDentalDulceNombre.Tests                                                   # xUnit tests
dotnet test ClinicaDentalDulceNombre.Tests --filter "FullyQualifiedName~CedulaHelperTests"   # single class
dotnet test ClinicaDentalDulceNombre.Tests --filter "Categoria!=Integracion"                 # skip LocalDB integration tests
dotnet test ClinicaDentalDulceNombre.Tests --filter "Categoria=Integracion"                  # only integration tests
```

- Tests never touch `bdClinicaDental`. Unit and in-memory tests use no database at all.
- Integration tests (`Integracion/`, `[Trait("Categoria", "Integracion")]`) use `BaseDatosTemporalFixture`: it creates a throwaway database on `(localdb)\MSSQLLocalDB` named `ClinicaPrueba_<8 hex>_tmp`, runs `Database/esquema_inicial.sql` plus every `Database/migraciones/*.sql` in name order (read as Windows-1252, split on `GO`, `USE [bdClinicaDental]` rewritten), and drops it afterwards (orphans older than 2 h are cleaned on the next run). `ScriptSql` refuses any other database name and any script that still references `[bdClinicaDental]` (`USE` or three-part names). Write them with `[Collection(ColeccionBaseDatosTemporal.Nombre)]` and `[HechoIntegracion]` / `[TeoriaIntegracion]` instead of `[Fact]` / `[Theory]`: they are reported as skipped when LocalDB is missing or `CLINICA_OMITIR_INTEGRACION=1`. The database is shared by all integration classes, so use unique data (e.g. a GUID suffix in emails). Because every migration runs here, a new migration that fails on a fresh database breaks these tests.
- `Autorizacion/AutorizacionRutasTests.cs` is a route × role matrix (anonymous, Paciente, Doctor, Administrador) run in-memory with `Microsoft.AspNetCore.Mvc.Testing`; `FabricaAppPruebas` swaps the connection string for a non-existent server and authenticates from an `X-Rol-Prueba` header while keeping the real cookie redirects. When adding a controller or action, add its routes to the matching group (`RutasPublicas`, `RutasConSesion`, `RutasPersonal`, `RutasSoloPaciente`). The `X-Id-Prueba` header sets the user id (`NameIdentifier`, default `1`). For HTTP tests against real data, `Integracion/FabricaAppBaseTemporal` runs the same app on the LocalDB temporary database (see `OdontogramaVistasTests`, which checks that a patient only sees their own odontogramas).
- The xUnit project `ClinicaDentalDulceNombre.Tests/` lives *inside* the web project folder, so `ClinicaDentalDulceNombre.csproj` explicitly removes `ClinicaDentalDulceNombre.Tests\**` from its items. Keep that exclusion if the folder moves or new test projects are added.
- If the app is running (from `dotnet run` or Visual Studio), building fails with MSB3021/MSB3027 because `bin\Debug\net8.0\ClinicaDentalDulceNombre.exe`/`.dll` are locked; these are not compile errors. Build to another folder instead (`-p:OutDir=<other dir>`) or stop the app.
- No linters are configured.

## Database

- SQL Server, connection string `DefaultConnection` in `appsettings.json` (points at a local `SQLEXPRESS` instance, database `bdClinicaDental`, Windows auth).
- `Database/esquema_inicial.sql` is an SSMS-generated script of the full schema: 12 tables plus every stored procedure the code calls (`sp_listar_pacientes`, `sp_obtener_paciente_por_id`, etc.). It starts with `USE [bdClinicaDental]` (no `CREATE DATABASE`) and contains no seed data. It is encoded in Windows-1252, not UTF-8 — preserve that encoding when editing so accented characters don't break.
- Schema changes after the baseline go in numbered, re-runnable scripts under `Database/migraciones/` (e.g. `001_agregar_cedula_pacientes.sql`), same Windows-1252 encoding. The user runs them manually in SSMS — never execute SQL against the database. Deploy order: SQL first, then code (new SP parameters get `= NULL` defaults so old callers keep working).
- `Database/demo/` holds sample-data scripts that are not migrations (not run by the test fixture's migration pass, never deployed). They run in a transaction and default to a dry run (`@solo_simular = 1`).
- Most data access goes through these stored procedures. When adding or changing a repository method, add a migration that alters the matching SP.
- SP write operations return an `@p_respuesta` OUTPUT code. For patients: `1` ok, `0` duplicate email, `-1` error, `-2` not found, `-3` duplicate cédula (mapped to `ResultadoPaciente` in `PacienteADORepository.cs`).
- **Standard for write SPs (new ones and any you alter):** besides `@p_respuesta INT OUTPUT`, declare `@p_mensaje_error NVARCHAR(4000) = NULL OUTPUT` right after it. Set it to NULL at the start of the body; in the `CATCH`, after `ROLLBACK` and `SET @p_respuesta = -1`, fill it with `LEFT(N'Error ' + CAST(ERROR_NUMBER() AS NVARCHAR(10)) + N' en ' + ISNULL(ERROR_PROCEDURE(), N'(desconocido)') + N', línea ' + CAST(ERROR_LINE() AS NVARCHAR(10)) + N': ' + ERROR_MESSAGE(), 4000)`. In C#, add `ErrorProcedimiento.CrearParametro()` (`Data/ErrorProcedimiento.cs`) to the command and, when the response is `-1`, log `ErrorProcedimiento.Leer(param)` with `ILogger` (inject `ILogger<T>` into the repository). Never show that text to the user (it can contain record data such as the duplicated value); show a generic message. Reference: migration `003_errores_sp_pacientes.sql`, `PacienteADORepository`, `AuthController.Register`. Because the code sends the new parameter, the SQL migration must be deployed before the code.
- Patient cédula: Costa Rican cédula física, stored as 9 digits without dashes, displayed `X-XXXX-XXXX`. Normalize/validate/format via `Helpers/CedulaHelper.cs`; `wwwroot/js/cedula-mask.js` formats any `<input data-cedula-mask>`. Optional in admin forms, required in `Auth/Register`.
- EF Core SqlServer is referenced in the csproj but **not used**; there is no DbContext or migrations. All data access is raw ADO.NET (`Microsoft.Data.SqlClient`).

## Architecture

- **Controllers** (`Controllers/*ADOController.cs`) take a concrete repository via constructor DI and render Razor views under `Views/<ControllerName>/`. Status messages go through `TempData["SuccessMessage"]` / `TempData["ErrorMessage"]` (Auth uses `TempData["Error"]`/`["Info"]`). Dropdown data is passed via `ViewBag` and must be reloaded on POST failure paths.
- **Repositories** (`Data/*ADORepository.cs`) are plain classes (no interfaces) registered as scoped in `Program.cs`. Each one reads the connection string from `IConfiguration`, opens a `SqlConnection` per method, and maps `SqlDataReader` columns (snake_case) to model properties (`Paciente_id`, `Fecha_nacimiento`, ...) by hand. A new repository must be registered in `Program.cs`.
- **Audit log**: repositories write to the `BitacoraMovimientos` table themselves after inserts/updates via a private `RegistrarBitacora(operacion, tabla, idRegistro, detalle)` helper duplicated in each repository. Follow this pattern for new write operations.
- **Duplicate controllers**: `CitaADOController` (role-aware, the main one) and `CitasController` (older basic CRUD) both use `CitaADORepository` and have separate view folders.
- **PDF reports**: `Data/PdfGeneratorService.cs` (iTextSharp.LGPLv2.Core) generates reports; controllers expose `Reportes` views and actions returning PDF files.
- **Diagnosis images** are uploaded by `DiagnosticoADOController` to `wwwroot/images/diagnosticos/` with GUID filenames; the stored path is `/images/diagnosticos/<guid>.<ext>`.

## Authentication & roles

- Cookie authentication (`/Auth/Login`, 8h sliding) plus session. `AuthController` does its own SQL directly (it does not use `AuthRepository`/`IAuthRepository`, which are not registered in DI) and hashes passwords with ASP.NET Identity's `PasswordHasher<string>`. There is no plaintext fallback: a `password_hash` that isn't an Identity hash (or is NULL) never authenticates, and the user recovers access via "Olvidé mi contraseña" (`ForgotPassword`/`ResetPassword` work with a NULL hash and store a V3 hash). Migration `002_limpiar_passwords_texto_plano.sql` nulls out legacy plaintext values. `Models/PasswordHasher.cs` (namespace `ClinicaDentalDulceNombre.Helpers`) only supplies token/random-password helpers.
- Claims set on login: `NameIdentifier` (user id), `Name`, `Email`, `Role`. Login only queries `Doctores` and `Pacientes`, so the only roles actually issued are `Doctor` and `Paciente`; `Administrador` is referenced but not yet issued (the Doctor acts as admin). Role names live in `Helpers/Roles.cs` (`Roles.Personal` = `"Doctor,Administrador"`).
- Authorization: `Program.cs` sets a global `FallbackPolicy` requiring an authenticated user, so every action needs a session unless marked `[AllowAnonymous]`. Public actions: `Home` (Index, Privacy, DescargarManual, AccessDenied, Error), `Auth` (Login, Register, ForgotPassword, ResetPassword), all of `AyudaADO`, and `VersionADO/Index`. Put `[AllowAnonymous]` on individual actions, not on a class that has any protected action: a class-level `[AllowAnonymous]` overrides `[Authorize]` on its actions.
- Staff-only controllers carry `[Authorize(Roles = Roles.Personal)]`: `PacienteADO`, `DoctorADO`, `RolADO`, `TratamientoADO`, `DiagnosticoADO`, `BitacoraADO`, `Citas` (legacy). Patients hitting them are redirected to `/Home/AccessDenied`. `CitaADOController` is open to any signed-in user and filters by role inside each action (`User.FindFirst(ClaimTypes.Role)`): patients only see/create their own appointments, doctors toggle between "mis citas" and management view.
- `Auth/Login` POST honors `ReturnUrl` only when `Url.IsLocalUrl` passes.
- Email: `IEmailService` is bound to `DevelopmentEmailService` (does not send; it logs the password-reset link to the console and writes it to a temp file); `EmailService` is the SMTP implementation using the `EmailSettings` config section.
