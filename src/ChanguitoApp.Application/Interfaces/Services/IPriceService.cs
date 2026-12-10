using ChanguitoApp.Application.DTOs.Price;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IPriceService
    {
        Task<PriceResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<PriceResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<PriceResponseDto> CreateAsync(CreatePriceDto dto, CancellationToken ct = default);
        Task<PriceResponseDto> UpdateAsync(Guid id, UpdatePriceDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
