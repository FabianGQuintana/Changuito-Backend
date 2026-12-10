using ChanguitoApp.Application.DTOs.Category;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface ICategoryService
    {
        Task<CategoryResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<CategoryResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto, CancellationToken ct = default);
        Task<CategoryResponseDto> UpdateAsync(Guid id, UpdateCategoryDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
