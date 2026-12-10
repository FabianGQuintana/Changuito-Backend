namespace ChanguitoApp.Application.DTOs.Price
{
    public class UpdatePriceDto
    {
        public decimal Value { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Quantity { get; set; } = string.Empty;
    }
}
