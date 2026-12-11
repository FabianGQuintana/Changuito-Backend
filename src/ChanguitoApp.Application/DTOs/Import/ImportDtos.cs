namespace ChanguitoApp.Application.DTOs.Import
{
    public class ImportRunResponseDto
    {
        public Guid Id { get; set; }
        public string Source { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string RunStatus { get; set; } = string.Empty;
        public string? SourceVersion { get; set; }
        public int RetailsRead { get; set; }
        public int RetailsCreated { get; set; }
        public int RowsRead { get; set; }
        public int RowsSkipped { get; set; }
        public int ProductsCreated { get; set; }
        public int PricesCreated { get; set; }
        public int PricesUnchanged { get; set; }
        public int Unmatched { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class UnmatchedRetailProductDto
    {
        public Guid Id { get; set; }
        public Guid RetailId { get; set; }
        public string RetailName { get; set; } = string.Empty;
        public string ExternalId { get; set; } = string.Empty;
        public string? Ean { get; set; }
        public string RawName { get; set; } = string.Empty;
        public string? RawBrand { get; set; }
        public decimal? RawQuantity { get; set; }
        public string? RawUnit { get; set; }
        public decimal? RawPrice { get; set; }
        public DateTime LastSeenAt { get; set; }
    }

    public class LinkRetailProductDto
    {
        public Guid ProductId { get; set; }
    }

    public class ImportEnqueuedDto
    {
        public string Source { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
