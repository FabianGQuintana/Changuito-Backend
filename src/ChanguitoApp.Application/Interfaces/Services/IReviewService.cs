using ChanguitoApp.Application.DTOs.Review;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IReviewService
    {
        Task<ReviewResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ReviewResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<ReviewResponseDto> CreateAsync(CreateReviewDto dto, CancellationToken ct = default);
        Task<ReviewResponseDto> UpdateAsync(Guid id, UpdateReviewDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
