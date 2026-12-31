using System;
using ClinicaDentalDulceNombre.Helpers;

namespace ClinicaDentalDulceNombre.Models
{
    public class SistemaInfo
    {
        public string NombreSistema { get; set; }
        public string VersionActual { get; set; }
        public DateTime FechaCompilacion { get; set; }
        public string Ambiente { get; set; }
        public string Framework { get; set; }
        public string BaseDatos { get; set; }
        public string Servidor { get; set; }
        public DateTime FechaServidor { get; set; }

        public SistemaInfo()
        {
            NombreSistema = "Clínica Dental Dulce Nombre";
            Framework = "ASP.NET Core 8.0";
            BaseDatos = "Microsoft SQL Server 2022";
            FechaServidor = HoraCostaRica.Ahora;
        }

        // Propiedad calculada para mostrar información resumida
        public string InformacionResumida =>
            $"{NombreSistema} v{VersionActual} - {Ambiente}";

        // Propiedad para mostrar tiempo de actividad
        public string TiempoActividad =>
            $"Desde {FechaCompilacion:dd/MM/yyyy HH:mm}";
    }
}