# Hoja de ruta comercial: Clínica Dental Dulce Nombre

Fecha: diciembre 2026. Base: rama `master` después del PR #1 (cédula, odontograma, tratamiento opcional, montos en colones).

Objetivo: que la clínica Dulce Nombre use el sistema en producción de forma segura y, después, venderlo a otras clínicas dentales de Costa Rica.

> **Aviso legal.** Este documento no es asesoría legal ni tributaria. Los puntos marcados con **⚖️ Confirmar** deben revisarse con un abogado (idealmente con experiencia en protección de datos y salud), con la PRODHAB, con el Ministerio de Hacienda o con un contador, según el caso.

Esfuerzo estimado, pensado para noches y sábados con Claude Code:
- **P (pequeño):** 1 a 3 sesiones.
- **M (mediano):** 1 a 3 semanas.
- **G (grande):** más de un mes, en varios pasos.

---

## 1. Estado actual

### Lo que está sólido
- **Acceso:** política global que exige sesión; controladores del personal con `[Authorize(Roles = Roles.Personal)]`; sin contraseñas en texto plano (hash de ASP.NET Identity); `ReturnUrl` solo local.
- **Matriz de permisos probada:** `AutorizacionRutasTests` cubre cada ruta con cada rol.
- **741 pruebas automáticas:** unitarias, HTTP en memoria, integración sobre una base temporal en LocalDB y pruebas de Node del editor.
- **Migraciones numeradas y re-ejecutables** (001 a 005), aplicadas a mano en SSMS.
- **Odontograma completo:** editor, solo lectura, historial, regla de 24 horas validada en SQL, "Mis odontogramas" para el paciente.
- **Cédula costarricense** validada y con formato; **montos en colones** con cultura es-CR fija.
- **Errores de SQL** van al log y no a la pantalla (pacientes y diagnósticos).

### Lo incompleto o de demostración
| Qué | Dónde | Efecto |
|---|---|---|
| El correo no se envía | `Program.cs` registra `DevelopmentEmailService`; `Services/EmailService.cs` solo tiene la interfaz; no existe implementación SMTP | "Olvidé mi contraseña" dice que envió un correo que nunca sale |
| ~~Estadísticas inventadas~~ **Resuelto (1.2)** | `PerfilController`: 5/12/4.8 para doctores y 3/8 para pacientes | El perfil muestra números falsos |
| ~~Caja "Debug Info"~~ **Resuelto (1.2)** | `Views/Perfil/Index.cshtml` muestra email, tipo y **cadena de conexión** si el controlador llena `ViewBag` | Riesgo de mostrar datos internos; además hace `console.log` del email |
| ~~"Último acceso"~~ **Resuelto (1.2)** | Perfil muestra la fecha de hoy, no el último acceso real | Dato engañoso |
| Rol Administrador | Existe en el código, pero el login nunca lo asigna | El doctor hace de administrador; no hay recepcionista |
| Pacientes sin cuenta | El personal crea pacientes sin contraseña y no hay invitación | El paciente no puede entrar (ver análisis previo de "Activar cuenta") |
| Disponibilidad del doctor | `sp_verificar_disponibilidad_doctor` solo compara la **hora exacta** | Dos citas a las 9:00 y 9:15 con el mismo doctor se aceptan |
| Controladores duplicados | `CitasController` (viejo) y `CitaADOController` | Dos formas de hacer lo mismo |
| Proyecto de EF Core sin uso | Referenciado en el `.csproj` | Peso y confusión |
| ~~Logs~~ **Resuelto (1.3)** | Nivel `Debug` en todos los ambientes; `Console.WriteLine` en `Program.cs`; logs con emails en `AuthController` | Datos personales en los logs |

### Deuda técnica importante
1. ~~**Imágenes clínicas en el repositorio y públicas.**~~ **Resuelto (tarea 1.1).** Las 25 imágenes de `wwwroot/images/diagnosticos/` eran de prueba, no de pacientes reales, así que no hizo falta reescribir el historial de git. Se quitó la imagen del diagnóstico (el odontograma la reemplaza), se borró la carpeta y quedó en `.gitignore`. La columna `Diagnosticos.imagen` queda sin uso hasta una migración futura.
2. **Bitácora sin usuario.** `BitacoraMovimientos` no tiene columna de quién hizo el cambio (el odontograma lo mete en el texto del detalle). No registra lecturas del expediente.
3. **SQL directo en `AuthController`** en lugar de procedimientos; `AuthRepository` existe pero no se usa.
4. **Transacciones anidadas:** procedimientos con su propio `BEGIN TRAN`/`ROLLBACK` llamados dentro de transacciones de C# rompen en los caminos de error.
5. **`RegistrarBitacora` duplicado** en cada repositorio.
6. **Puertos fijos** con `UseUrls` en `Program.cs` (estorba en cualquier hosting).
7. ~~**Fechas sin zona horaria:** `DateTime.Now` del servidor. En Azure el servidor está en UTC: las citas y la regla de 24 horas se correrían 6 horas.~~ **Resuelto (1.4).**
8. **Columnas `text`** (obsoletas en SQL Server) en `Citas.motivo` y `BitacoraMovimientos.detalle`.
9. **Sin CI:** las pruebas solo corren en tu máquina.

---

## 2. Funciones que una clínica espera

Leyenda: **Imprescindible** (sin esto una clínica no lo adopta o no puede operar legalmente), **Importante** (lo pedirán pronto), **Puede esperar**.

| Función | Estado actual | Prioridad | Comentario |
|---|---|---|---|
| Agenda y calendario | Lista de citas; sin vista de calendario, sin duración, sin horario del doctor | **Imprescindible** | Vista día/semana por doctor, duración de cita, horario laboral y bloqueos (vacaciones, almuerzo), validación de traslapes |
| Recordatorios de cita | No existen | **Imprescindible** | Correo primero; WhatsApp después (es lo que usan los pacientes en CR, pero tiene costo y trámite con Meta) |
| Expediente clínico | Diagnósticos + odontograma + datos básicos | **Imprescindible** | Falta anamnesis/historia médica (alergias, medicamentos, enfermedades, embarazo), notas de evolución por consulta, alertas visibles ("alérgico a penicilina") |
| Adjuntos (radiografías, fotos) | No existen (la imagen del diagnóstico se quitó; el odontograma la reemplaza) | **Cuando una clínica lo pida** | Almacenamiento privado servido por un controlador con permiso (nunca `wwwroot`), varios archivos por paciente, PDF y DICOM más adelante (tarea 2.6) |
| Consentimientos informados | No existen | **Imprescindible** | Plantillas por procedimiento, firma (en pantalla o escaneada), PDF guardado en el expediente. ⚖️ Confirmar requisitos de validez de la firma |
| Planes de tratamiento y presupuestos | Tratamiento con costo por diagnóstico | **Importante** | Plan con varias piezas y fases, presupuesto imprimible, aceptado/rechazado, avance |
| Cobros y pagos | No existen | **Importante** | Cuenta del paciente, abonos, saldos, métodos (efectivo, tarjeta, SINPE Móvil), cierre de caja |
| Facturación electrónica de Hacienda | No existe | **Imprescindible para cobrar** (ver nota) | Mejor integrar con un proveedor autorizado que construirla desde cero |
| Reportes | PDF de citas, diagnósticos, bitácora | **Importante** | Ingresos por período, citas atendidas/canceladas/inasistencias, tratamientos más comunes, saldos pendientes |
| Roles recepción / asistente | Solo Doctor y Paciente | **Imprescindible** | Recepcionista: agenda y cobros, sin expediente clínico |
| Portal del paciente | Mis citas y Mis odontogramas | Importante | Activación de cuenta, citas futuras, documentos firmados |
| Inventario de materiales | No existe | **Puede esperar** | Pocas clínicas pequeñas lo usan bien; resolver con Excel al inicio |
| Agenda en línea pública | No existe | Puede esperar | Reservas desde la web con aprobación de la clínica |
| Integración con CCSS/EDUS | No existe | Puede esperar / no aplica | Clínicas privadas normalmente no la necesitan |

**Nota sobre facturación electrónica.** En Costa Rica los servicios profesionales deben emitir comprobantes electrónicos de Hacienda. Construir la firma XML, el envío a la API y el manejo de respuestas es un proyecto grande y con cambios de versión frecuentes. Recomendación: en la Fase 1 la clínica sigue facturando con la herramienta que ya usa; en la Fase 2 se integra con un proveedor (hay varios en el país con API) y el sistema solo envía los datos del cobro. ⚖️ Confirmar con un contador: régimen de la clínica, tarifa de IVA aplicable a servicios de salud privados y si los pagos con tarjeta o SINPE cambian algo.

---

## 3. Producción

### Hosting (recomendación)
| Opción | Ventajas | Desventajas | Costo aproximado* |
|---|---|---|---|
| **Azure App Service (Linux) + Azure SQL Database** (recomendada) | El stack ya es .NET + SQL Server; respaldos automáticos de Azure SQL; HTTPS administrado; despliegue desde GitHub Actions | Requiere cambiar `DateTime.Now`, rutas de archivos y fuentes del PDF (Arial no existe en Linux; incrustarla en el proyecto o usar plan Windows) | App Service B1 + Azure SQL básica/serverless: del orden de US$20–60/mes |
| VPS (Hetzner, DigitalOcean) con Docker + SQL Server Express | Más barato | Tú administras sistema operativo, parches, respaldos y seguridad: mucho trabajo para noches y sábados | US$10–30/mes |
| Servidor en la clínica | Sin mensualidad | Sin respaldo fuera del sitio, depende de la electricidad e internet de la clínica; no escala a otras clínicas | Hardware |

\*Precios orientativos; verificar en la calculadora de Azure antes de decidir. Revisar si los datos deben quedarse en una región específica (⚖️ Confirmar transferencia internacional de datos de salud, sección 4).

### Base de datos y respaldos
- Azure SQL trae respaldos automáticos con restauración a un punto en el tiempo (7 días o más según el plan). Configurar retención larga (semanal/mensual).
- **Prueba de restauración mensual:** restaurar a una base de prueba y abrir la app contra ella. Un respaldo que nunca se restauró no cuenta.
- Respaldar también los archivos (radiografías, consentimientos) en Blob Storage con *soft delete* y versionado.
- Las migraciones siguen siendo manuales al inicio (como hoy), con un procedimiento escrito: respaldo → migración → despliegue del código → prueba rápida.

### HTTPS y dominio
- Dominio propio (`.com` o `.cr`; el `.cr` se compra en NIC Costa Rica). Certificado administrado gratuito de App Service.
- Quitar `UseUrls` fijo; activar HSTS (ya existe fuera de desarrollo) y cookies `Secure`.

### Logs y monitoreo
- Application Insights (errores, tiempos, disponibilidad) con alertas por correo.
- Nivel de log `Warning` en producción; quitar emails y datos de pacientes de los mensajes de log.
- Prueba de disponibilidad cada 5 minutos a `/health` (agregar ese endpoint).

### Secretos
- Nada de contraseñas en `appsettings.json`. Desarrollo: User Secrets. Producción: configuración de App Service o Azure Key Vault.
- Conexión a Azure SQL con identidad administrada (sin contraseña) cuando sea posible.

### Despliegue (CI/CD)
- **GitHub Actions, paso 1:** en cada PR, compilar y correr las pruebas que no necesitan LocalDB (`--filter "Categoria!=Integracion"`). Las de integración pueden correr en un runner Windows con LocalDB o con un contenedor de SQL Server.
- **Paso 2:** al fusionar en `master`, publicar en un *slot* de pruebas (staging); probar; intercambiar a producción. Así una actualización no tumba el sistema y se puede revertir.

### Actualizaciones sin perder datos
- Regla actual (mantenerla): SQL primero, después el código; parámetros nuevos con `= NULL`.
- Nunca borrar columnas en la misma versión en que se dejan de usar: primero se deja de usar, en una versión posterior se borran.
- Respaldo manual antes de cada migración, aunque Azure tenga automáticos.

---

## 4. Seguridad y privacidad

### Revisión de riesgos (OWASP Top 10, resumen)
| Riesgo | Estado | Acción |
|---|---|---|
| A01 Control de acceso | Bien a nivel de rutas; las imágenes de diagnóstico públicas se eliminaron (tarea 1.1) | Los adjuntos futuros (2.6) se sirven por un controlador con permiso; revisar que cada acción valide que el registro pertenece al paciente/clínica |
| A02 Fallas criptográficas | Hash de Identity correcto; tokens de recuperación guardados en claro | Guardar hash del token; HTTPS obligatorio |
| A03 Inyección | Procedimientos y parámetros; sin SQL concatenado visto | Mantener; revisar consultas nuevas en cada PR |
| A04 Diseño inseguro | Sin límite de intentos de login; registro abierto crea duplicados | Bloqueo temporal tras intentos fallidos; invitación "Activar cuenta" |
| A05 Configuración | Logs en Debug, caja "Debug Info", puertos fijos | Limpiar antes de producción |
| A06 Componentes vulnerables | Sin revisión automática | Dependabot en GitHub; `dotnet list package --vulnerable` en CI |
| A07 Autenticación | Contraseña mínima de 6 caracteres; sin 2FA | Mínimo 10–12; 2FA para el personal en Fase 2 |
| A09 Registro y monitoreo | Bitácora sin usuario ni IP; no registra lecturas | Agregar usuario, IP y "ver expediente" |
| A10 SSRF | No aplica hoy | — |

### Roles y permisos
- Roles mínimos: **Administrador de clínica**, **Odontólogo**, **Asistente/Recepción**, **Paciente**. Hoy solo existen Doctor y Paciente en el login.
- Recepción no debe ver el expediente clínico completo (principio de mínimo privilegio).
- Un odontólogo ve todos los pacientes de su clínica (práctico en clínicas pequeñas), pero toda lectura queda en la bitácora.

### Bitácora
- Agregar `id_usuario`, `rol`, `ip`, fecha en UTC, y registrar también **consultas del expediente** (quién abrió la ficha de quién).
- No permitir que nadie la edite ni la borre desde la app.

### Datos de salud: lo que pide la Ley 8968 (resumen general)
La Ley 8968 (Protección de la Persona frente al Tratamiento de sus Datos Personales) y su reglamento consideran los datos de salud como **datos sensibles**. En términos generales:
- **Consentimiento informado** del titular para recoger y tratar sus datos, indicando fines, destinatarios y derechos. Para datos sensibles el estándar es más estricto.
- **Derechos del titular:** acceso, rectificación y supresión (con las excepciones legales, por ejemplo la conservación del expediente clínico).
- **Medidas de seguridad** técnicas y organizativas proporcionales al riesgo.
- **Confidencialidad** de quienes manejan los datos.
- **Registro de bases de datos ante la PRODHAB** en ciertos casos.

**⚖️ Confirmar con abogado o PRODHAB** (no estoy seguro de estos puntos):
1. Si la base de datos de la clínica **debe inscribirse en la PRODHAB** y quién la inscribe: cada clínica (responsable) o tú como proveedor (encargado).
2. Si el modelo SaaS te convierte en **encargado del tratamiento** y qué contrato de encargo exige la ley.
3. Si alojar datos de salud **fuera de Costa Rica** (Azure en EE. UU. u otra región) requiere consentimiento expreso o cláusulas especiales.
4. El **plazo mínimo de conservación** del expediente clínico odontológico y si los datos pueden borrarse cuando el paciente lo pide.
5. Requisitos del **expediente clínico** según la Ley General de Salud, su reglamento y el **Colegio de Cirujanos Dentistas de Costa Rica**: contenido mínimo, firma del profesional, si se permite expediente totalmente electrónico, correcciones (no se borra, se anota).
6. Validez de **consentimientos firmados en pantalla** frente a firma digital certificada (BCCR) o firma en papel escaneada.
7. Obligación de **notificar brechas** de seguridad y en qué plazo.
8. Edad a partir de la cual un menor puede tener su propia cuenta y quién da el consentimiento.

Lo que sí conviene hacer en el sistema, sea cual sea la respuesta: casilla de consentimiento con texto versionado al registrar o invitar pacientes, guardar fecha y versión aceptada, exportar los datos de un paciente (derecho de acceso), y que las correcciones del expediente queden con historial (ya ocurre con el odontograma por versiones).

---

## 5. Venta a varias clínicas

### Opción A: SaaS multi-clínica (una app, datos separados por clínica) — **recomendada**
- **Cambio de arquitectura:** tabla `Clinicas` y columna `id_clinica` en todas las tablas de negocio (pacientes, doctores, citas, diagnósticos, tratamientos, odontogramas, bitácora, archivos). El `id_clinica` sale del usuario en sesión (claim), **nunca** de la URL.
- **Aislamiento:** todos los procedimientos reciben `@p_id_clinica` y filtran por él. Reforzar con *Row-Level Security* de SQL Server para que un error en una consulta no muestre datos de otra clínica. Pruebas automáticas que intenten leer datos de otra clínica en cada ruta (extender la matriz `AutorizacionRutasTests`).
- **Unicidad por clínica:** email y cédula hoy son únicos globales; pasan a ser únicos por clínica (`UNIQUE (id_clinica, email)`).
- **Ventajas:** una sola actualización para todos, un solo servidor, costo por clínica bajo, respaldos centralizados.
- **Desventajas:** un error de aislamiento expone datos de salud de otras clínicas; migración grande sobre el esquema actual.

### Opción B: una instalación por clínica
- **Cambio de arquitectura:** casi ninguno. Una base y un App Service (o slot) por clínica.
- **Ventajas:** aislamiento total; empezar a vender sin tocar el esquema.
- **Desventajas:** cada actualización se despliega N veces; costos de hosting por cliente (US$20–60/mes cada uno); con 10 clínicas ya no se puede mantener de noche y los sábados.

**Recomendación:** empezar la segunda clínica con **B** (rápido, seguro) mientras se prepara **A**, y migrar a A antes de la tercera o cuarta clínica. Automatizar B desde el inicio (plantilla de infraestructura y el mismo pipeline) hace la transición más fácil.

### Configuración por clínica
- Nombre, logo, colores, dirección, teléfono, cédula jurídica, datos para facturación.
- Horarios por doctor, duración por tipo de cita, feriados.
- Catálogo de tratamientos y precios propios.
- Textos de consentimientos y política de privacidad propios.
- Plantillas de correo y de PDF con el logo de la clínica.

### Alta de clínicas nuevas
- Pantalla interna de "superadministrador" (solo tú) para crear una clínica, su primer usuario administrador y cargar catálogos base.
- Importación de pacientes desde Excel/CSV (las clínicas vienen de papel o de otro sistema).

### Licencias o suscripción
- Suscripción mensual por clínica, con precio según número de odontólogos o sillas.
- Al inicio, cobro manual (factura electrónica tuya + transferencia/SINPE). Una pasarela de pagos recurrentes puede esperar a la Fase 3.
- El sistema debe poder **suspender** una clínica morosa sin borrar sus datos, y **exportarle** todos sus datos si se va.

### Soporte
- Canal único (correo o WhatsApp Business) con horario publicado.
- Base de conocimiento (el FAQ que ya existe en `AyudaADO`).
- Acuerdo de nivel de servicio sencillo: horario de soporte, tiempo de respuesta, ventana de mantenimiento.

---

## 6. Lo que no es código

| Entregable | Estado | Comentario |
|---|---|---|
| Manual de usuario | Existe `wwwroot/documentos/ManualdeUsuarioClinicaDentalDulceNombre.pdf` (anterior al odontograma) | Actualizar; mejor como páginas de ayuda dentro de la app + videos cortos por tarea |
| Términos y condiciones (del servicio) | No existe | ⚖️ Redactar con abogado |
| Política de privacidad (para pacientes) | No existe | ⚖️ Debe cumplir Ley 8968; cada clínica es responsable de sus pacientes |
| Contrato con la clínica | No existe | ⚖️ Incluir: servicio, precio, SLA, responsabilidad, **contrato de encargo de tratamiento de datos**, propiedad de los datos, salida y devolución de datos, confidencialidad |
| Capacitación | No existe | 2 sesiones de 1,5 h (recepción y odontólogos) + acompañamiento la primera semana |
| Precio de referencia | Sin definir | Ver abajo |
| Figura legal y facturación tuya | — | ⚖️ Persona física con actividad económica o sociedad; inscripción en Hacienda para facturar la suscripción |

**Precio de referencia (orientativo, validar con clínicas reales):**
- Implementación inicial: ₡75 000 – ₡150 000 (configuración, importación de pacientes, capacitación).
- Suscripción: ₡25 000 – ₡45 000 por mes por clínica pequeña (1–2 odontólogos), más ₡10 000 – ₡15 000 por odontólogo adicional.
- Con el costo de Azure por clínica (Opción B) entre US$20 y US$60, el precio debe cubrirlo con margen; en la Opción A el costo por clínica baja mucho.
- La clínica Dulce Nombre puede ser cliente piloto con descuento a cambio de retroalimentación y de ser referencia.

---

## 7. Hoja de ruta

Cada tarea es un PR pequeño con pruebas, como en las fases del odontograma. "Dep." indica de qué depende.

### Fase 1: Dulce Nombre en producción de forma segura

Meta: la clínica usa el sistema con datos reales, en internet, con respaldos y sin exponer datos de salud. Duración realista: 2 a 3 meses.

| # | Tarea | Esf. | Dep. |
|---|---|---|---|
| 1.1 | ✅ **Resuelta:** imágenes de diagnósticos. Eran de prueba (sin reescribir el historial); la función se eliminó porque el odontograma la reemplaza, la carpeta se borró y quedó en `.gitignore`. Pendiente menor: migración que borre la columna `Diagnosticos.imagen` y el parámetro `@p_imagen` | P | — |
| 1.2 | ✅ **Resuelta (dic. 2026):** sin caja "Debug Info" ni `console.log` en el Perfil; estadísticas reales (próximas citas, completadas, próxima cita) por el id de la sesión; "Sesión iniciada" real (claim del login; no hay columna de último acceso, sería una migración) y sin datos inventados | P | — |
| 1.3 | ✅ **Resuelta (dic. 2026):** nivel `Warning` fuera de desarrollo, sin `Console.WriteLine` ni `UseUrls` (los puertos de desarrollo pasan a `appsettings.Development.json`), sin emails, nombres, tokens ni enlace de recuperación en los logs (`ConfiguracionProduccionTests`). Queda `DevelopmentEmailService`, que se reemplaza en 1.5 | P | — |
| 1.4 | ✅ **Resuelta (dic. 2026):** hora de Costa Rica independiente del servidor: `HoraCostaRica` en C# y `dbo.fn_ahora_costa_rica()` en SQL (migración 006: valores por defecto, procedimientos de diagnóstico, contacto y odontograma, bitácora). Requiere SQL Server 2016+ (`AT TIME ZONE`) | M | — |
| 1.5 | Envío real de correo (SMTP con MailKit, secretos fuera del repo, URL base configurada) | P | — |
| 1.6 | Invitación "Activar cuenta" y recuperación con token hasheado ligado al paciente (migración 006) | M | 1.5 |
| 1.7 | Límite de intentos de login y contraseña mínima de 10 caracteres | P | — |
| 1.8 | Roles reales: Administrador y Recepción (migración + login + matriz de permisos) | M | — |
| 1.9 | Bitácora con usuario, IP y lecturas del expediente | M | 1.8 |
| 1.10 | Agenda: duración de cita, horario del doctor y validación de traslapes (duración, traslapes y citas en el pasado resueltos con la migración 007; falta el horario laboral y los bloqueos) | M | 1.4 |
| 1.11 | Vista de calendario día/semana (FullCalendar o similar) | M | 1.10 |
| 1.12 | Recordatorio de cita por correo 24 h antes (tarea en segundo plano) | P | 1.5, 1.10 |
| 1.13 | Historia médica del paciente (alergias, medicamentos, condiciones) con alerta visible | M | — |
| 1.14 | Consentimiento de datos del paciente (casilla con texto versionado) y política de privacidad publicada | P | ⚖️ texto del abogado |
| 1.15 | CI en GitHub Actions: compilar y pruebas en cada PR; Dependabot | P | — |
| 1.16 | Infraestructura Azure: App Service + Azure SQL + dominio + HTTPS + Application Insights + secretos en configuración | M | 1.3, 1.5 |
| 1.17 | Fuente Arial incrustada en el proyecto para los PDF (Linux no la tiene) | P | 1.16 |
| 1.18 | Respaldos: retención larga, respaldo de archivos y **primera prueba de restauración** documentada | P | 1.16 |
| 1.19 | Despliegue automático a staging + intercambio a producción | M | 1.15, 1.16 |
| 1.20 | Carga inicial de datos reales (pacientes, tratamientos y precios) y manual actualizado + capacitación | M | todo lo anterior |

Orden sugerido (1.1 ya resuelta): 1.2 → 1.3 → 1.15 (seguridad básica y red de pruebas), luego 1.5 → 1.6 → 1.7 → 1.8 → 1.9, luego 1.4 → 1.10 → 1.11 → 1.12 → 1.13 → 1.14, y al final 1.16 → 1.20.

**Antes de salir a producción:** consulta con abogado sobre los puntos ⚖️ 1 a 5 de la sección 4.

### Fase 2: lista para la segunda clínica

Meta: otra clínica puede usar el sistema sin que tú cambies código. Duración realista: 3 a 4 meses.

| # | Tarea | Esf. | Dep. |
|---|---|---|---|
| 2.1 | Configuración por clínica: nombre, logo, colores, datos de contacto en una tabla (no en el código) | M | Fase 1 |
| 2.2 | Despliegue por clínica automatizado (Opción B): plantilla de infraestructura y pipeline parametrizado | M | 1.19 |
| 2.3 | Planes de tratamiento y presupuestos imprimibles | G | 1.13 |
| 2.4 | Cobros y pagos: cuenta del paciente, abonos, saldos, cierre de caja | G | 2.3 |
| 2.5 | Facturación electrónica vía proveedor autorizado (API) | M | 2.4, ⚖️ contador |
| 2.6 | Adjuntos: varias radiografías/documentos por paciente, en Blob Storage privado. **Solo cuando una clínica lo pida** (hoy el odontograma cubre lo que hacía la imagen del diagnóstico) | M | 1.16 |
| 2.7 | Consentimientos informados por procedimiento con firma y PDF (guardados en almacenamiento privado; si 2.6 todavía no existe, se crea aquí la parte mínima) | M | 1.16, ⚖️ validez de firma |
| 2.8 | Reportes de gestión: ingresos, citas atendidas/inasistencias, saldos | M | 2.4 |
| 2.9 | Importación de pacientes desde Excel/CSV | P | — |
| 2.10 | Exportación de todos los datos de un paciente y de la clínica | P | — |
| 2.11 | 2FA para el personal | P | 1.8 |
| 2.12 | Limpieza: quitar `CitasController` viejo, EF Core sin uso y `AuthRepository`; pasar el SQL de `AuthController` a procedimientos | M | — |
| 2.13 | Documentos comerciales: contrato, términos, política de privacidad modelo, SLA, lista de precios | M | ⚖️ abogado |
| 2.14 | Prueba de penetración básica (OWASP ZAP automático + revisión manual) | P | Fase 1 |

### Fase 3: crecer

| # | Tarea | Esf. | Dep. |
|---|---|---|---|
| 3.1 | Multi-clínica real (Opción A): `id_clinica` en todo, Row-Level Security, pruebas de aislamiento, migración de las instalaciones B | G | Fase 2 |
| 3.2 | Panel de superadministrador: alta, suspensión y facturación de clínicas | M | 3.1 |
| 3.3 | Recordatorios por WhatsApp (API oficial de WhatsApp Business) | M | 1.12 |
| 3.4 | Reservas en línea desde la web de la clínica | M | 1.11 |
| 3.5 | Portal del paciente ampliado: documentos, presupuestos, pagos | M | 2.3, 2.4 |
| 3.6 | Inventario de materiales | M | — |
| 3.7 | Cobro de suscripción automático (pasarela de pagos recurrentes) | M | 3.2 |
| 3.8 | App móvil o PWA para el odontólogo | G | — |
| 3.9 | Visor de radiografías DICOM | G | 2.6 |

---

## Siguiente paso recomendado

Las tareas 1.1, 1.2, 1.3 y 1.4 quedaron resueltas (diciembre 2026); de la 1.10 ya están la duración de las citas, la validación de traslapes (doctor y paciente) y el bloqueo de citas nuevas en el pasado (migración 007); falta el horario laboral del doctor y los bloqueos. Después, seguir con **1.5 (envío real de correo)**: es pequeña, desbloquea 1.6 (activar cuenta) y 1.12 (recordatorios), y reemplaza `DevelopmentEmailService`, que hoy está registrado también en producción.
