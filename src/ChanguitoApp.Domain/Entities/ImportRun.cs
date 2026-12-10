using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Domain.Entities
{
    /// <summary>
    /// Resultado de una corrida de carga automática de productos y precios (RF-42).
    /// </summary>
    public class ImportRun : BaseEntity
    {
        // "SEPA", "VTEX:carrefour"...
        public required string Source { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public ImportRunStatus RunStatus { get; set; }

        // Versión del archivo leído (URL + fecha de publicación, o tamaño + fecha del zip local).
        // Si no cambió desde la última corrida exitosa, la carga se saltea.
        public string? SourceVersion { get; set; }

        public int RetailsRead { get; set; }
        public int RetailsCreated { get; set; }
        public int RowsRead { get; set; }
        public int RowsSkipped { get; set; }
        public int ProductsCreated { get; set; }
        public int PricesCreated { get; set; }
        public int PricesUnchanged { get; set; }
        public int Unmatched { get; set; }

        // Resumen; el detalle va al log
        public string? ErrorMessage { get; set; }
    }
}
