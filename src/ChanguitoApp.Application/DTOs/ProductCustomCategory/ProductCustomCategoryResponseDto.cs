namespace ChanguitoApp.Application.DTOs.ProductCustomCategory
{
    public class ProductCustomCategoryResponseDto
    {
        public Guid Id { get; set; }
        public Guid CustomCategoryId { get; set; }
        public string? CustomCategoryName { get; set; }
        public Guid ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductBrand { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
    }
}
