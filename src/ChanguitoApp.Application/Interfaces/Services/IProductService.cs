using ChanguitoApp.Application.DTOs.Product;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IProductService
    {
        Task<ProductResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ProductResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<List<ProductResponseDto>> GetAllAsync(ProductQueryDto query, CancellationToken ct = default);
        Task<BulkCategorizeResultDto> BulkCategorizeAsync(BulkCategorizeProductsDto dto, CancellationToken ct = default);
        Task<AutoCategorizeResultDto> AutoCategorizeAsync(bool dryRun, CancellationToken ct = default);
        Task<ProductResponseDto> CreateAsync(CreateProductDto dto, CancellationToken ct = default);
        Task<ProductResponseDto> UpdateAsync(Guid id, UpdateProductDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
