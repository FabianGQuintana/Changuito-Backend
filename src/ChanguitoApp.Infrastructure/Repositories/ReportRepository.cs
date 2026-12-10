using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ReportRepository : GenericRepository<Report>, IReportRepository
    {
        public ReportRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<Report>> GetByUserAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(r => r.Price)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

        public async Task<IEnumerable<Report>> GetByPriceAsync(Guid priceId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Where(r => r.PriceId == priceId)
                .ToListAsync(ct);

        // Para el panel admin (por ejemplo, los reportes pendientes)
        public async Task<IEnumerable<Report>> GetByStatusAsync(StatusReport status, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Price)
                .Where(r => r.Status == status)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync(ct);

        public async Task<Report?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
            => await _dbSet
                .Include(r => r.User)
                .Include(r => r.Price)
                .FirstOrDefaultAsync(r => r.Id == id, ct);
    }
}
