using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ReportRepository : GenericRepository<Report>, IReportRepository
    {
        public ReportRepository(ChanguitoDbContext context) : base(context) { }

        private IQueryable<Report> GetEnrichedQuery()
            => _dbSet
                .Include(r => r.User)
                .Include(r => r.ResolvedByUser)
                .Include(r => r.GeneratedPrice)
                .Include(r => r.Price)
                    .ThenInclude(p => p.Product)
                .Include(r => r.Price)
                    .ThenInclude(p => p.Retail);

        public async Task<IEnumerable<Report>> GetByUserAsync(Guid userId, CancellationToken ct = default)
            => await GetEnrichedQuery()
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

        public async Task<IEnumerable<Report>> GetByPriceAsync(Guid priceId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Where(r => r.PriceId == priceId)
                .ToListAsync(ct);

        // Para el panel admin (por ejemplo, cola FIFO de reportes pendientes)
        public async Task<IEnumerable<Report>> GetByStatusAsync(StatusReport status, CancellationToken ct = default)
            => await GetEnrichedQuery()
                .AsNoTracking()
                .Where(r => r.Status == status)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync(ct);

        // Historial de reportes resueltos (aprobados y/o rechazados), más recientes primero
        public async Task<IEnumerable<Report>> GetResolutionHistoryAsync(
            StatusReport? status = null,
            CancellationToken ct = default)
        {
            var query = GetEnrichedQuery()
                .AsNoTracking()
                .Where(r => r.Status != StatusReport.Pending);

            if (status.HasValue)
            {
                query = query.Where(r => r.Status == status.Value);
            }

            return await query
                .OrderByDescending(r => r.ResolvedAtUtc ?? r.LastModifiedAt ?? r.CreatedAt)
                .ToListAsync(ct);
        }

        public async Task<Report?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
            => await GetEnrichedQuery()
                .FirstOrDefaultAsync(r => r.Id == id, ct);
    }
}
