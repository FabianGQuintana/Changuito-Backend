using ChanguitoApp.Application.DTOs.Product;

namespace ChanguitoApp.Application.DTOs.CustomCategory
{
    public class CustomCategoryResponseDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastModifiedAt { get; set; }
        public List<ProductResponseDto>? Products { get; set; }
    }
}