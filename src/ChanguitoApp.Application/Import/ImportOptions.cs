namespace ChanguitoApp.Application.Import
{
    /// <summary>Sección "Import" de appsettings.json.</summary>
    public class ImportOptions
    {
        public const string SectionName = "Import";

        /// <summary>Categoría a la que van los productos nuevos hasta enriquecerlos.</summary>
        public string UncategorizedCategoryName { get; set; } = "Sin categorizar";

        /// <summary>Si una corrida trae menos de este porcentaje de filas que la última exitosa, se marca como sospechosa.</summary>
        public int MinRowsPercentOfPrevious { get; set; } = 10;

        public ImportScheduleOptions Schedule { get; set; } = new();
    }

    public class ImportScheduleOptions
    {
        /// <summary>Si es false, el worker no corre solo (se puede seguir pidiendo a mano).</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Hora UTC de la corrida diaria. 07:00 UTC = 04:00 en Argentina.</summary>
        public string DailyAtUtc { get; set; } = "07:00";

        /// <summary>Fuentes que corre el worker programado.</summary>
        public List<string> Sources { get; set; } = new() { "SEPA" };
    }
}
