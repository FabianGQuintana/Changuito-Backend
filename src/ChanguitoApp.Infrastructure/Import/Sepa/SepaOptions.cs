namespace ChanguitoApp.Infrastructure.Import.Sepa
{
    /// <summary>Sección "Import:Sepa" de appsettings.json.</summary>
    public class SepaOptions
    {
        public const string SectionName = "Import:Sepa";

        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Zip ya descargado (ej. "C:/datos/sepa_jueves.zip"). Si está vacío, se descarga el último
        /// publicado usando <see cref="DatasetApiUrl"/>.
        /// </summary>
        public string? LocalZipPath { get; set; }

        /// <summary>API CKAN del dataset; lista los zips diarios publicados.</summary>
        public string DatasetApiUrl { get; set; } =
            "https://datos.produccion.gob.ar/api/3/action/package_show?id=sepa-precios";

        /// <summary>
        /// Valores aceptados de sucursales_provincia. SEPA usa códigos ISO 3166-2: Corrientes es "AR-W".
        /// </summary>
        public List<string> Provinces { get; set; } = new() { "AR-W" };

        /// <summary>Si tiene valores, además filtra por sucursales_localidad (ej. "Corrientes"). Vacío = toda la provincia.</summary>
        public List<string> Localities { get; set; } = new();

        public string UserAgent { get; set; } = "ChanguitoBot/1.0 (proyecto académico)";

        public int DownloadTimeoutMinutes { get; set; } = 30;
    }
}
