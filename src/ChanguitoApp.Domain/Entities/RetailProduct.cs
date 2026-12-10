namespace ChanguitoApp.Domain.Entities
{
    /// <summary>
    /// Un producto tal como lo vende un comercio en una fuente externa (SEPA, VTEX...).
    /// Guarda el dato crudo y su asociación con nuestro <see cref="Product"/>.
    /// </summary>
    public class RetailProduct : BaseEntity
    {
        // Null mientras no se pudo asociar a un Product (queda para revisión del admin)
        public Guid? ProductId { get; set; }
        public Product? Product { get; set; }

        public Guid RetailId { get; set; }
        public Retail Retail { get; set; } = null!;

        // id_producto de SEPA o SKU de VTEX
        public required string ExternalId { get; set; }
        public string? Ean { get; set; }

        // Datos tal cual vinieron de la fuente
        public required string RawName { get; set; }
        public string? RawBrand { get; set; }
        public decimal? RawQuantity { get; set; }
        public string? RawUnit { get; set; }

        // Último precio informado por la fuente. Sirve para crear el Price apenas el admin lo asocia
        public decimal? RawPrice { get; set; }

        // UTC. Si deja de aparecer en las cargas, el comercio lo discontinuó
        public DateTime LastSeenAt { get; set; }
    }
}
