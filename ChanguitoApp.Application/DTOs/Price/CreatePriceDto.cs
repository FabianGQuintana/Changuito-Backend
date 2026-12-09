namespace ChanguitoApp.Application.DTOs.Price
{
    public class CreatePriceDto
    {
        public decimal Value { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Quantity { get; set; } = string.Empty;
        public Guid RetailId { get; set; }
        public Guid ProductId { get; set; }
    }
}