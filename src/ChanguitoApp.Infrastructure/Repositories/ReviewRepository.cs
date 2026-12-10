using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ReviewRepository : GenericRepository<Review>, IReviewRepository
    {
        public ReviewRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<Review>> GetByRetailAsync(Guid retailId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.RetailId == retailId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

        public async Task<IEnumerable<Review>> GetByUserAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(r => r.Retail)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

        public async Task<Review?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);

        public async Task<Review?> GetByUserAndRetailAsync(Guid userId, Guid retailId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(r => r.UserId == userId && r.RetailId == retailId, ct);

        public async Task<double> GetAverageScoreAsync(Guid retailId, CancellationToken ct = default)
            => await _dbSet.Where(r => r.RetailId == retailId)
                .Select(r => (double?)r.Score)
                .AverageAsync(ct) ?? 0;

        public async Task<int> CountByRetailAsync(Guid retailId, CancellationToken ct = default)
            => await _dbSet.CountAsync(r => r.RetailId == retailId, ct);
    }
}
