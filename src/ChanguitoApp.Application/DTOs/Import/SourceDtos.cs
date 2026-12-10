namespace ChanguitoApp.Application.DTOs.Import
{
    /// <summary>Sucursal tal como la entrega una fuente externa (ya filtrada por provincia).</summary>
    public record SourceRetailDto(
        string ExternalId,
        string Chain,
        string Name,
        string? Url,
        string? Street,
        string? Number,
        double? Latitude,
        double? Longitude,
        string? Locality,
        string? Province,
        IReadOnlyDictionary<DayOfWeek, string> OpeningHours);

    /// <summary>Fila cruda de producto + precio de una sucursal.</summary>
    public record SourceRowDto(
        string ProductExternalId,
        string? Ean,
        string Name,
        string? Brand,
        decimal? Quantity,
        string? Unit,
        decimal Price);

    /// <summary>Una sucursal con todas sus filas. Las fuentes entregan de a una para acotar la memoria.</summary>
    public record SourceBranchDto(
        SourceRetailDto Retail,
        IReadOnlyList<SourceRowDto> Rows,
        int SkippedRows);
}
