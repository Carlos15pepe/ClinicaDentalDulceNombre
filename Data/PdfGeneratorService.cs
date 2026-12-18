using iTextSharp.text;
using iTextSharp.text.pdf;
using ClinicaDentalDulceNombre.Models;
using ClinicaDentalDulceNombre.Helpers;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace ClinicaDentalDulceNombre.Data
{
    /*
        SERVICIO: PdfGeneratorService
        DESCRIPCIÓN: Genera reportes en formato PDF para diferentes módulos del sistema
        FUNCIONALIDADES: Generación de reportes de citas, diagnósticos, bitácora y versiones
        ALCANCE: Proporciona servicios de generación de documentos PDF para todo el sistema
    */
    public class PdfGeneratorService
    {
        /*
            MÉTODO: GenerarReporteCitas
            DESCRIPCIÓN: Genera un reporte en PDF con la lista de citas médicas
            PARÁMETROS: citas (lista de citas), fechaInicio y fechaFin (filtros opcionales)
            RETORNO: byte[] con el contenido del PDF generado
            USO: Para generar reportes imprimibles del módulo de citas
        */
        public byte[] GenerarReporteCitas(List<Cita> citas, DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document document = new Document(PageSize.A4.Rotate(), 25, 25, 30, 30);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);

                document.Open();

                // Logo y Encabezado
                AgregarEncabezado(document);

                // Título del Reporte
                AgregarTituloCitas(document, fechaInicio, fechaFin);

                // Tabla de Citas
                AgregarTablaCitas(document, citas);

                // Pie de Página
                AgregarPiePagina(document, citas.Count, "citas");

                document.Close();
                return ms.ToArray();
            }
        }

        /*
            MÉTODO: GenerarReporteDiagnosticos
            DESCRIPCIÓN: Genera un reporte en PDF con la lista de diagnósticos médicos
            PARÁMETROS: diagnosticos (lista de diagnósticos), fechaInicio y fechaFin (filtros opcionales)
            RETORNO: byte[] con el contenido del PDF generado
            USO: Para generar reportes imprimibles del módulo de diagnósticos
        */
        public byte[] GenerarReporteDiagnosticos(List<Diagnostico> diagnosticos, DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document document = new Document(PageSize.A4.Rotate(), 25, 25, 30, 30);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);

                document.Open();

                // Logo y Encabezado
                AgregarEncabezado(document);

                // Título del Reporte
                AgregarTituloDiagnosticos(document, fechaInicio, fechaFin);

                // Tabla de Diagnosticos
                AgregarTablaDiagnosticos(document, diagnosticos);

                // Pie de Página
                AgregarPiePagina(document, diagnosticos.Count, "diagnósticos");

                document.Close();
                return ms.ToArray();
            }
        }

        /*
            MÉTODO PRIVADO: AgregarEncabezado
            DESCRIPCIÓN: Agrega el encabezado común a todos los reportes PDF
            PARÁMETROS: document (documento PDF en construcción)
            USO: Para estandarizar el encabezado en todos los reportes del sistema
        */
        private void AgregarEncabezado(Document document)
        {
            // Título principal
            Font tituloFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18, new BaseColor(51, 51, 51));
            Paragraph titulo = new Paragraph("CLÍNICA DENTAL DULCE NOMBRE", tituloFont);
            titulo.Alignment = Element.ALIGN_CENTER;
            titulo.SpacingAfter = 10f;
            document.Add(titulo);

            // Subtítulo
            Font subtituloFont = FontFactory.GetFont(FontFactory.HELVETICA, 12, new BaseColor(128, 128, 128));
            Paragraph subtitulo = new Paragraph("Sistema de Gestión Dental", subtituloFont);
            subtitulo.Alignment = Element.ALIGN_CENTER;
            subtitulo.SpacingAfter = 20f;
            document.Add(subtitulo);
        }

        /*
            MÉTODO PRIVADO: AgregarTituloCitas
            DESCRIPCIÓN: Agrega el título específico para reportes de citas
            PARÁMETROS: document (documento PDF), fechaInicio y fechaFin (filtros aplicados)
            USO: Para personalizar el título según el tipo de reporte y filtros
        */
        private void AgregarTituloCitas(Document document, DateTime? fechaInicio, DateTime? fechaFin)
        {
            Font tituloFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(0, 0, 255));
            string tituloTexto = "REPORTE DE CITAS MÉDICAS";

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                tituloTexto += $" - Del {fechaInicio.Value:dd/MM/yyyy} al {fechaFin.Value:dd/MM/yyyy}";
            }
            else
            {
                tituloTexto += " - Todas las citas";
            }

            Paragraph titulo = new Paragraph(tituloTexto, tituloFont);
            titulo.Alignment = Element.ALIGN_CENTER;
            titulo.SpacingAfter = 15f;
            document.Add(titulo);

            // Línea separadora
            Paragraph linea = new Paragraph(new Chunk(new iTextSharp.text.pdf.draw.LineSeparator(0.5f, 100f, new BaseColor(211, 211, 211), Element.ALIGN_CENTER, -1)));
            linea.SpacingAfter = 15f;
            document.Add(linea);
        }

        /*
            MÉTODO PRIVADO: AgregarTituloDiagnosticos
            DESCRIPCIÓN: Agrega el título específico para reportes de diagnósticos
            PARÁMETROS: document (documento PDF), fechaInicio y fechaFin (filtros aplicados)
            USO: Para personalizar el título según el tipo de reporte y filtros
        */
        private void AgregarTituloDiagnosticos(Document document, DateTime? fechaInicio, DateTime? fechaFin)
        {
            Font tituloFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(0, 100, 0)); // Verde oscuro
            string tituloTexto = "REPORTE DE DIAGNÓSTICOS MÉDICOS";

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                tituloTexto += $" - Del {fechaInicio.Value:dd/MM/yyyy} al {fechaFin.Value:dd/MM/yyyy}";
            }
            else
            {
                tituloTexto += " - Todos los diagnósticos";
            }

            Paragraph titulo = new Paragraph(tituloTexto, tituloFont);
            titulo.Alignment = Element.ALIGN_CENTER;
            titulo.SpacingAfter = 15f;
            document.Add(titulo);

            // Línea separadora
            Paragraph linea = new Paragraph(new Chunk(new iTextSharp.text.pdf.draw.LineSeparator(0.5f, 100f, new BaseColor(211, 211, 211), Element.ALIGN_CENTER, -1)));
            linea.SpacingAfter = 15f;
            document.Add(linea);
        }

        /*
            MÉTODO PRIVADO: AgregarTablaCitas
            DESCRIPCIÓN: Construye y agrega la tabla de citas al documento PDF
            PARÁMETROS: document (documento PDF), citas (lista de citas a mostrar)
            USO: Para presentar los datos de citas en formato tabular organizado
        */
        private void AgregarTablaCitas(Document document, List<Cita> citas)
        {
            PdfPTable table = new PdfPTable(6);
            table.WidthPercentage = 100;
            table.SetWidths(new float[] { 1f, 2f, 2f, 2f, 3f, 1.5f });

            // Encabezados de la tabla
            AgregarCeldaEncabezado(table, "ID");
            AgregarCeldaEncabezado(table, "PACIENTE");
            AgregarCeldaEncabezado(table, "DOCTOR");
            AgregarCeldaEncabezado(table, "FECHA Y HORA");
            AgregarCeldaEncabezado(table, "MOTIVO");
            AgregarCeldaEncabezado(table, "ESTADO");

            // Datos de las citas
            foreach (var cita in citas)
            {
                AgregarCeldaDatos(table, cita.Cita_id.ToString());
                AgregarCeldaDatos(table, cita.Paciente_nombre ?? "N/A");
                AgregarCeldaDatos(table, $"{cita.Doctor_nombre ?? "N/A"}\n({cita.Doctor_especialidad ?? "Sin especialidad"})");
                AgregarCeldaDatos(table, cita.Fecha_hora.ToString("dd/MM/yyyy\nhh:mm tt"));
                AgregarCeldaDatos(table, cita.Motivo ?? "Sin motivo especificado");
                AgregarCeldaEstado(table, cita.Estado ?? "programada");
            }

            document.Add(table);
        }

        /*
            MÉTODO PRIVADO: AgregarTablaDiagnosticos
            DESCRIPCIÓN: Construye y agrega la tabla de diagnósticos al documento PDF
            PARÁMETROS: document (documento PDF), diagnosticos (lista de diagnósticos a mostrar)
            USO: Para presentar los datos de diagnósticos en formato tabular organizado
        */
        private void AgregarTablaDiagnosticos(Document document, List<Diagnostico> diagnosticos)
        {
            PdfPTable table = new PdfPTable(8);
            table.WidthPercentage = 100;
            table.SetWidths(new float[] { 0.8f, 1.2f, 1.5f, 1.5f, 1.2f, 2f, 1f, 1f });

            // Encabezados de la tabla
            AgregarCeldaEncabezado(table, "ID");
            AgregarCeldaEncabezado(table, "FECHA DIAG.");
            AgregarCeldaEncabezado(table, "PACIENTE");
            AgregarCeldaEncabezado(table, "DOCTOR");
            AgregarCeldaEncabezado(table, "TRATAMIENTO");
            AgregarCeldaEncabezado(table, "COMENTARIO");
            AgregarCeldaEncabezado(table, "COSTO");
            AgregarCeldaEncabezado(table, "FECHA CITA");

            // Datos de los diagnósticos
            foreach (var diagnostico in diagnosticos)
            {
                AgregarCeldaDatos(table, diagnostico.IdDiagnostico.ToString());
                AgregarCeldaDatos(table, diagnostico.FechaDiagnostico.ToString("dd/MM/yyyy"));
                AgregarCeldaDatos(table, diagnostico.PacienteNombre ?? "N/A");
                AgregarCeldaDatos(table, $"{diagnostico.DoctorNombre ?? "N/A"}\n({diagnostico.DoctorEspecialidad ?? "Sin especialidad"})");
                AgregarCeldaDatos(table, diagnostico.TratamientoParaMostrar);
                AgregarCeldaDatos(table, diagnostico.Comentario ?? "Sin comentarios");
                AgregarCeldaMonto(table, diagnostico.Costo);
                AgregarCeldaDatos(table, diagnostico.CitaFecha ?? "N/A");
            }

            document.Add(table);
        }

        /*
            MÉTODO PRIVADO: AgregarCeldaEncabezado
            DESCRIPCIÓN: Crea una celda de encabezado estilizada para las tablas PDF
            PARÁMETROS: table (tabla PDF), texto (contenido de la celda)
            USO: Para estandarizar el estilo de los encabezados en todas las tablas
        */
        private void AgregarCeldaEncabezado(PdfPTable table, string texto)
        {
            Font font = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, new BaseColor(255, 255, 255));
            PdfPCell cell = new PdfPCell(new Phrase(texto, font));
            cell.BackgroundColor = new BaseColor(0, 102, 204); // Azul
            cell.HorizontalAlignment = Element.ALIGN_CENTER;
            cell.Padding = 8f;
            table.AddCell(cell);
        }

        /*
            MÉTODO PRIVADO: AgregarCeldaDatos
            DESCRIPCIÓN: Crea una celda de datos normal para las tablas PDF
            PARÁMETROS: table (tabla PDF), texto (contenido de la celda)
            USO: Para estandarizar el estilo de las celdas de datos en todas las tablas
        */
        /*
            MONTOS EN COLONES
            Helvetica (fuente estándar de PDF, codificación Windows-1252) no tiene el signo "₡":
            el monto saldría sin símbolo. Para la celda del costo se incrusta Arial (mismas
            medidas que Helvetica, sí tiene "₡"). Si Arial no está en el servidor se usa
            Helvetica y el símbolo se escribe como "CRC".
        */
        private static readonly Lazy<BaseFont?> ArialUnicode = new(() =>
        {
            var ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            try
            {
                return File.Exists(ruta) ? BaseFont.CreateFont(ruta, BaseFont.IDENTITY_H, BaseFont.EMBEDDED) : null;
            }
            catch (Exception)
            {
                return null; // fuente dañada o sin permiso de lectura: se usa la alternativa
            }
        });

        public static Font FuenteMonto(float tamano = 9) =>
            ArialUnicode.Value is { } arial
                ? new Font(arial, tamano, Font.NORMAL, new BaseColor(0, 0, 0))
                : FontFactory.GetFont(FontFactory.HELVETICA, tamano, new BaseColor(0, 0, 0));

        // Texto del monto tal como queda en el PDF: "₡25 000,00", "—" sin monto, o "CRC 25 000,00"
        // si la fuente no puede dibujar "₡"
        public static string TextoMonto(decimal? monto, Font fuente)
        {
            var texto = MonedaHelper.Formatear(monto);
            return fuente.BaseFont is { } bf && !bf.CharExists(MonedaHelper.SimboloColon)
                ? texto.Replace(MonedaHelper.SimboloColon.ToString(), "CRC ")
                : texto;
        }

        private void AgregarCeldaMonto(PdfPTable table, decimal? monto)
        {
            var font = FuenteMonto();
            PdfPCell cell = new PdfPCell(new Phrase(TextoMonto(monto, font), font));
            cell.Padding = 6f;
            cell.VerticalAlignment = Element.ALIGN_MIDDLE;
            table.AddCell(cell);
        }

        private void AgregarCeldaDatos(PdfPTable table, string texto)
        {
            Font font = FontFactory.GetFont(FontFactory.HELVETICA, 9, new BaseColor(0, 0, 0));
            PdfPCell cell = new PdfPCell(new Phrase(texto, font));
            cell.Padding = 6f;
            cell.VerticalAlignment = Element.ALIGN_MIDDLE;
            table.AddCell(cell);
        }

        /*
            MÉTODO PRIVADO: AgregarCeldaEstado
            DESCRIPCIÓN: Crea una celda de estado con colores según el estado de la cita
            PARÁMETROS: table (tabla PDF), estado (estado de la cita a mostrar)
            USO: Para visualizar estados de citas con código de colores intuitivo
        */
        private void AgregarCeldaEstado(PdfPTable table, string estado)
        {
            Font font = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, new BaseColor(255, 255, 255));
            BaseColor colorFondo;

            switch (estado.ToLower())
            {
                case "programada":
                    colorFondo = new BaseColor(255, 193, 7); // Amarillo
                    break;
                case "completada":
                    colorFondo = new BaseColor(40, 167, 69); // Verde
                    break;
                case "cancelada":
                    colorFondo = new BaseColor(220, 53, 69); // Rojo
                    break;
                default:
                    colorFondo = new BaseColor(108, 117, 125); // Gris
                    break;
            }

            PdfPCell cell = new PdfPCell(new Phrase(estado.ToUpper(), font));
            cell.BackgroundColor = colorFondo;
            cell.HorizontalAlignment = Element.ALIGN_CENTER;
            cell.Padding = 6f;
            table.AddCell(cell);
        }

        /*
            MÉTODO PRIVADO: AgregarPiePagina
            DESCRIPCIÓN: Agrega el pie de página común a todos los reportes PDF
            PARÁMETROS: document (documento PDF), totalRegistros (cantidad de registros), tipoRegistro (tipo de datos)
            USO: Para estandarizar el pie de página con información de totales y fecha de generación
        */
        private void AgregarPiePagina(Document document, int totalRegistros, string tipoRegistro)
        {
            // Línea separadora
            Paragraph linea = new Paragraph(new Chunk(new iTextSharp.text.pdf.draw.LineSeparator(0.5f, 100f, new BaseColor(211, 211, 211), Element.ALIGN_CENTER, -1)));
            linea.SpacingBefore = 20f;
            linea.SpacingAfter = 10f;
            document.Add(linea);

            // Información del reporte
            Font infoFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(51, 51, 51));
            Paragraph info = new Paragraph();
            info.Add(new Chunk($"Total de {tipoRegistro}: {totalRegistros} | ", infoFont));
            info.Add(new Chunk($"Fecha de generación: {HoraCostaRica.Ahora:dd/MM/yyyy HH:mm} | ", infoFont));
            info.Add(new Chunk("Sistema Clínica Dental Dulce Nombre", infoFont));
            info.Alignment = Element.ALIGN_CENTER;
            document.Add(info);
        }

        /*
            MÉTODO: GenerarReporteBitacora
            DESCRIPCIÓN: Genera un reporte en PDF con los registros de la bitácora del sistema
            PARÁMETROS: bitacora (lista de registros), fechaInicio y fechaFin (filtros opcionales)
            RETORNO: byte[] con el contenido del PDF generado
            USO: Para generar reportes de auditoría y trazabilidad del sistema
        */
        public byte[] GenerarReporteBitacora(List<Bitacora> bitacora, DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document document = new Document(PageSize.A4.Rotate(), 25, 25, 30, 30);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);

                document.Open();

                // Logo y Encabezado
                AgregarEncabezado(document);

                // Título del Reporte
                AgregarTituloBitacora(document, fechaInicio, fechaFin);

                // Tabla de Bitácora
                AgregarTablaBitacora(document, bitacora);

                // Pie de Página
                AgregarPiePagina(document, bitacora.Count, "registros de bitácora");

                document.Close();
                return ms.ToArray();
            }
        }

        /*
            MÉTODO PRIVADO: AgregarTituloBitacora
            DESCRIPCIÓN: Agrega el título específico para reportes de bitácora
            PARÁMETROS: document (documento PDF), fechaInicio y fechaFin (filtros aplicados)
            USO: Para personalizar el título según el tipo de reporte y filtros
        */
        private void AgregarTituloBitacora(Document document, DateTime? fechaInicio, DateTime? fechaFin)
        {
            Font tituloFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(139, 0, 0)); // Rojo oscuro
            string tituloTexto = "REPORTE DE BITÁCORA DEL SISTEMA";

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                tituloTexto += $" - Del {fechaInicio.Value:dd/MM/yyyy} al {fechaFin.Value:dd/MM/yyyy}";
            }
            else
            {
                tituloTexto += " - Todos los registros";
            }

            Paragraph titulo = new Paragraph(tituloTexto, tituloFont);
            titulo.Alignment = Element.ALIGN_CENTER;
            titulo.SpacingAfter = 15f;
            document.Add(titulo);

            // Línea separadora
            Paragraph linea = new Paragraph(new Chunk(new iTextSharp.text.pdf.draw.LineSeparator(0.5f, 100f, new BaseColor(211, 211, 211), Element.ALIGN_CENTER, -1)));
            linea.SpacingAfter = 15f;
            document.Add(linea);
        }

        /*
            MÉTODO PRIVADO: AgregarTablaBitacora
            DESCRIPCIÓN: Construye y agrega la tabla de bitácora al documento PDF
            PARÁMETROS: document (documento PDF), bitacora (lista de registros de bitácora)
            USO: Para presentar los registros de auditoría en formato tabular organizado
        */
        private void AgregarTablaBitacora(Document document, List<Bitacora> bitacora)
        {
            PdfPTable table = new PdfPTable(6);
            table.WidthPercentage = 100;
            table.SetWidths(new float[] { 0.8f, 1.5f, 1.2f, 1.2f, 1f, 3f });

            // Encabezados de la tabla
            AgregarCeldaEncabezado(table, "ID");
            AgregarCeldaEncabezado(table, "FECHA Y HORA");
            AgregarCeldaEncabezado(table, "OPERACIÓN");
            AgregarCeldaEncabezado(table, "TABLA");
            AgregarCeldaEncabezado(table, "ID REGISTRO");
            AgregarCeldaEncabezado(table, "DETALLE");

            // Datos de la bitácora
            foreach (var registro in bitacora)
            {
                AgregarCeldaDatos(table, registro.IdBitacora.ToString());
                AgregarCeldaDatos(table, registro.FechaMovimiento.ToString("dd/MM/yyyy HH:mm:ss"));
                AgregarCeldaOperacion(table, registro.TipoOperacion);
                AgregarCeldaDatos(table, registro.NombreTabla);
                AgregarCeldaDatos(table, registro.IdRegistroAfectado.ToString());
                AgregarCeldaDatos(table, registro.Detalle ?? "Sin detalle");
            }

            document.Add(table);
        }

        /*
            MÉTODO PRIVADO: AgregarCeldaOperacion
            DESCRIPCIÓN: Crea una celda de operación con colores según el tipo de operación
            PARÁMETROS: table (tabla PDF), operacion (tipo de operación a mostrar)
            USO: Para visualizar tipos de operación con código de colores intuitivo
        */
        private void AgregarCeldaOperacion(PdfPTable table, string operacion)
        {
            Font font = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, new BaseColor(255, 255, 255));
            BaseColor colorFondo;

            switch (operacion.ToUpper())
            {
                case "INSERT":
                    colorFondo = new BaseColor(40, 167, 69); // Verde
                    break;
                case "UPDATE":
                    colorFondo = new BaseColor(255, 193, 7); // Amarillo
                    break;
                case "DELETE":
                    colorFondo = new BaseColor(220, 53, 69); // Rojo
                    break;
                default:
                    colorFondo = new BaseColor(108, 117, 125); // Gris
                    break;
            }

            PdfPCell cell = new PdfPCell(new Phrase(operacion.ToUpper(), font));
            cell.BackgroundColor = colorFondo;
            cell.HorizontalAlignment = Element.ALIGN_CENTER;
            cell.Padding = 6f;
            table.AddCell(cell);
        }

        /*
            MÉTODO: GenerarReporteVersion
            DESCRIPCIÓN: Genera un reporte en PDF con información de versión del sistema
            PARÁMETROS: version (información de versión), sistemaInfo (información del sistema), historial (historial de versiones)
            RETORNO: byte[] con el contenido del PDF generado
            USO: Para generar documentación técnica del sistema y sus versiones
        */
        public byte[] GenerarReporteVersion(VersionInfo version, SistemaInfo sistemaInfo, List<VersionInfo> historial)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document document = new Document(PageSize.A4, 25, 25, 30, 30);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);

                document.Open();

                // Encabezado
                AgregarEncabezado(document);

                // Título
                Font tituloFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, new BaseColor(0, 0, 139));
                Paragraph titulo = new Paragraph("REPORTE DE VERSIÓN DEL SISTEMA", tituloFont);
                titulo.Alignment = Element.ALIGN_CENTER;
                titulo.SpacingAfter = 15f;
                document.Add(titulo);

                // Información de la versión
                AgregarInformacionVersion(document, version, sistemaInfo);

                // Historial (si se proporciona)
                if (historial != null && historial.Count > 0)
                {
                    document.NewPage();
                    AgregarHistorialVersiones(document, historial);
                }

                // Pie de Página
                AgregarPiePagina(document, historial?.Count ?? 0, "versiones en el historial");

                document.Close();
                return ms.ToArray();
            }
        }

        /*
            MÉTODO PRIVADO: AgregarInformacionVersion
            DESCRIPCIÓN: Agrega la información detallada de la versión actual al documento PDF
            PARÁMETROS: document (documento PDF), version (información de versión), sistemaInfo (información del sistema)
            USO: Para estructurar la información técnica de la versión en el reporte
        */
        private void AgregarInformacionVersion(Document document, VersionInfo version, SistemaInfo sistemaInfo)
        {
            // Información de la Versión
            Font seccionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, new BaseColor(0, 0, 139));
            Paragraph tituloSeccion = new Paragraph("INFORMACIÓN DE LA VERSIÓN ACTUAL", seccionFont);
            tituloSeccion.SpacingBefore = 20f;
            tituloSeccion.SpacingAfter = 10f;
            document.Add(tituloSeccion);

            // Tabla de información básica
            PdfPTable tableInfo = new PdfPTable(2);
            tableInfo.WidthPercentage = 100;
            tableInfo.SetWidths(new float[] { 1f, 2f });

            // Agregar filas a la tabla
            AgregarFilaTablaInfo(tableInfo, "Número de Versión:", version.NumeroVersion);
            AgregarFilaTablaInfo(tableInfo, "Nombre:", version.NombreVersion);
            AgregarFilaTablaInfo(tableInfo, "Fecha Lanzamiento:", version.FechaLanzamiento.ToString("dd/MM/yyyy"));
            AgregarFilaTablaInfo(tableInfo, "Tipo:", version.TipoVersion);
            AgregarFilaTablaInfo(tableInfo, "Estado:", version.EsVersionActual ? "ACTUAL" : "ANTERIOR");

            document.Add(tableInfo);

            // Información del Sistema
            Paragraph tituloSistema = new Paragraph("INFORMACIÓN DEL SISTEMA", seccionFont);
            tituloSistema.SpacingBefore = 20f;
            tituloSistema.SpacingAfter = 10f;
            document.Add(tituloSistema);

            PdfPTable tableSistema = new PdfPTable(2);
            tableSistema.WidthPercentage = 100;
            tableSistema.SetWidths(new float[] { 1f, 2f });

            AgregarFilaTablaInfo(tableSistema, "Nombre del Sistema:", sistemaInfo.NombreSistema);
            AgregarFilaTablaInfo(tableSistema, "Versión:", sistemaInfo.VersionActual);
            AgregarFilaTablaInfo(tableSistema, "Ambiente:", sistemaInfo.Ambiente);
            AgregarFilaTablaInfo(tableSistema, "Framework:", sistemaInfo.Framework);
            AgregarFilaTablaInfo(tableSistema, "Base de Datos:", sistemaInfo.BaseDatos);
            AgregarFilaTablaInfo(tableSistema, "Servidor:", sistemaInfo.Servidor);
            AgregarFilaTablaInfo(tableSistema, "Fecha Compilación:", sistemaInfo.FechaCompilacion.ToString("dd/MM/yyyy HH:mm"));
            AgregarFilaTablaInfo(tableSistema, "Fecha Servidor:", sistemaInfo.FechaServidor.ToString("dd/MM/yyyy HH:mm"));

            document.Add(tableSistema);

            // Características Principales
            if (!string.IsNullOrEmpty(version.Caracteristicas))
            {
                Paragraph tituloCaracteristicas = new Paragraph("CARACTERÍSTICAS PRINCIPALES", seccionFont);
                tituloCaracteristicas.SpacingBefore = 20f;
                tituloCaracteristicas.SpacingAfter = 10f;
                document.Add(tituloCaracteristicas);

                Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(0, 0, 0));
                Paragraph caracteristicas = new Paragraph(version.Caracteristicas, normalFont);
                caracteristicas.SpacingAfter = 10f;
                document.Add(caracteristicas);
            }

            // Cambios y Mejoras
            if (!string.IsNullOrEmpty(version.Cambios))
            {
                Paragraph tituloCambios = new Paragraph("CAMBIOS Y MEJORAS", seccionFont);
                tituloCambios.SpacingBefore = 20f;
                tituloCambios.SpacingAfter = 10f;
                document.Add(tituloCambios);

                Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(0, 0, 0));
                Paragraph cambios = new Paragraph(version.Cambios, normalFont);
                cambios.SpacingAfter = 10f;
                document.Add(cambios);
            }

            // Correcciones de Errores
            if (!string.IsNullOrEmpty(version.Correcciones))
            {
                Paragraph tituloCorrecciones = new Paragraph("CORRECCIONES DE ERRORES", seccionFont);
                tituloCorrecciones.SpacingBefore = 20f;
                tituloCorrecciones.SpacingAfter = 10f;
                document.Add(tituloCorrecciones);

                Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(0, 0, 0));
                Paragraph correcciones = new Paragraph(version.Correcciones, normalFont);
                correcciones.SpacingAfter = 10f;
                document.Add(correcciones);
            }
        }

        /*
            MÉTODO PRIVADO: AgregarFilaTablaInfo
            DESCRIPCIÓN: Agrega una fila a las tablas de información
        */
        private void AgregarFilaTablaInfo(PdfPTable table, string etiqueta, string valor)
        {
            Font etiquetaFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, new BaseColor(0, 0, 0));
            Font valorFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(0, 0, 0));

            PdfPCell celdaEtiqueta = new PdfPCell(new Phrase(etiqueta, etiquetaFont));
            celdaEtiqueta.Padding = 5f;
            celdaEtiqueta.BorderWidth = 0.5f;
            celdaEtiqueta.BackgroundColor = new BaseColor(240, 240, 240);
            table.AddCell(celdaEtiqueta);

            PdfPCell celdaValor = new PdfPCell(new Phrase(valor, valorFont));
            celdaValor.Padding = 5f;
            celdaValor.BorderWidth = 0.5f;
            table.AddCell(celdaValor);
        }

        /*
            MÉTODO PRIVADO: AgregarHistorialVersiones
            DESCRIPCIÓN: Agrega el historial de versiones al documento PDF
            PARÁMETROS: document (documento PDF), historial (lista de versiones anteriores)
            USO: Para mostrar la evolución del sistema a través de sus versiones
        */
        private void AgregarHistorialVersiones(Document document, List<VersionInfo> historial)
        {
            Font seccionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, new BaseColor(0, 0, 139));
            Paragraph tituloSeccion = new Paragraph("HISTORIAL DE VERSIONES", seccionFont);
            tituloSeccion.SpacingBefore = 20f;
            tituloSeccion.SpacingAfter = 10f;
            document.Add(tituloSeccion);

            if (historial != null && historial.Count > 0)
            {
                // Ordenar por fecha descendente
                var historialOrdenado = historial.OrderByDescending(v => v.FechaLanzamiento).ToList();

                PdfPTable table = new PdfPTable(4);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 1f, 2f, 1.5f, 1f });

                // Encabezados de la tabla
                AgregarCeldaEncabezado(table, "VERSIÓN");
                AgregarCeldaEncabezado(table, "NOMBRE");
                AgregarCeldaEncabezado(table, "FECHA");
                AgregarCeldaEncabezado(table, "TIPO");

                // Datos del historial
                foreach (var version in historialOrdenado)
                {
                    AgregarCeldaDatos(table, version.NumeroVersion);
                    AgregarCeldaDatos(table, version.NombreVersion);
                    AgregarCeldaDatos(table, version.FechaLanzamiento.ToString("dd/MM/yyyy"));

                    // Celda con color según el tipo
                    string tipo = version.TipoVersion ?? "";
                    Font fontTipo = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, new BaseColor(255, 255, 255));
                    BaseColor colorFondo;

                    switch (tipo.ToLower())
                    {
                        case "estable":
                            colorFondo = new BaseColor(40, 167, 69); // Verde
                            break;
                        case "beta":
                            colorFondo = new BaseColor(255, 193, 7); // Amarillo
                            break;
                        case "alpha":
                            colorFondo = new BaseColor(220, 53, 69); // Rojo
                            break;
                        default:
                            colorFondo = new BaseColor(108, 117, 125); // Gris
                            break;
                    }

                    PdfPCell celdaTipo = new PdfPCell(new Phrase(tipo.ToUpper(), fontTipo));
                    celdaTipo.BackgroundColor = colorFondo;
                    celdaTipo.HorizontalAlignment = Element.ALIGN_CENTER;
                    celdaTipo.Padding = 5f;
                    table.AddCell(celdaTipo);
                }

                document.Add(table);
            }
            else
            {
                Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(128, 128, 128));
                Paragraph sinDatos = new Paragraph("No hay historial de versiones disponible.", normalFont);
                sinDatos.Alignment = Element.ALIGN_CENTER;
                document.Add(sinDatos);
            }
        }
    }
}