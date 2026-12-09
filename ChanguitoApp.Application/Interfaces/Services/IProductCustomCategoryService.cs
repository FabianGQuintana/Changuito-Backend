using ChanguitoApp.Application.DTOs.ProductCustomCategory;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IProductCustomCategoryService
    {
        Task<ProductCustomCategoryResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ProductCustomCategoryResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<List<ProductCustomCategoryResponseDto>> GetByCategoryAsync(Guid customCategoryId, CancellationToken ct = default);
        Task<List<ProductCustomCategoryResponseDto>> GetByProductAsync(Guid productId, CancellationToken ct = default);
        Task<ProductCustomCategoryResponseDto> CreateAsync(CreateProductCustomCategoryDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
