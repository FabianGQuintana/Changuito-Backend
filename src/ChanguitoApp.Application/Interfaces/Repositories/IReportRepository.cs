using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IReportRepository : IGenericRepository<Report>
    {
        Task<IEnumerable<Report>> GetByUserAsync(Guid userId, CancellationToken ct = default);
        Task<IEnumerable<Report>> GetByPriceAsync(Guid priceId, CancellationToken ct = default);
        Task<IEnumerable<Report>> GetByStatusAsync(StatusReport status, CancellationToken ct = default);
        Task<IEnumerable<Report>> GetResolutionHistoryAsync(StatusReport? status = null, CancellationToken ct = default);
        Task<Report?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    }
}
