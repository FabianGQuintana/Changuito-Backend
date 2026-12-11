using ChanguitoApp.Application.DTOs.Retail;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IRetailService
    {
        Task<RetailResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<RetailResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<List<RetailMapDto>> GetMapAsync(string? chain, CancellationToken ct = default);
        Task<RetailResponseDto> CreateAsync(CreateRetailDto dto, CancellationToken ct = default);
        Task<RetailResponseDto> UpdateAsync(Guid id, UpdateRetailDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
