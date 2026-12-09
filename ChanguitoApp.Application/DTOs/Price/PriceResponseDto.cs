namespace ChanguitoApp.Application.DTOs.Price
{
    public class PriceResponseDto
    {
        public Guid Id { get; set; }
        public decimal Value { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Quantity { get; set; } = string.Empty;
        public Guid RetailId { get; set; }
        public string? RetailName { get; set; }
        public Guid ProductId { get; set; }
        public string? ProductName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}