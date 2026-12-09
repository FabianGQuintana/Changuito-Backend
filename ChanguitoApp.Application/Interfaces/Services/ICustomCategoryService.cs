using ChanguitoApp.Application.DTOs.CustomCategory;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface ICustomCategoryService
    {
        Task<CustomCategoryResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<CustomCategoryResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<CustomCategoryResponseDto> CreateAsync(CreateCustomCategoryDto dto, CancellationToken ct = default);
        Task<CustomCategoryResponseDto> UpdateAsync(Guid id, UpdateCustomCategoryDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
