using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class RetailProductRepository : GenericRepository<RetailProduct>, IRetailProductRepository
    {
        public RetailProductRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<RetailProduct?> GetByExternalIdAsync(
            Guid retailId,
            string externalId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .FirstOrDefaultAsync(rp => rp.RetailId == retailId && rp.ExternalId == externalId, ct);
        }

        public async Task<List<RetailProduct>> GetByRetailAsync(Guid retailId, CancellationToken ct = default)
        {
            return await _dbSet
                .Where(rp => rp.RetailId == retailId)
                .ToListAsync(ct);
        }

        public async Task<IEnumerable<RetailProduct>> GetUnmatchedAsync(
            Guid? retailId,
            int take,
            CancellationToken ct = default)
        {
            var query = _dbSet
                .AsNoTracking()
                .Include(rp => rp.Retail)
                .Where(rp => rp.ProductId == null);

            if (retailId.HasValue)
                query = query.Where(rp => rp.RetailId == retailId.Value);

            return await query
                .OrderBy(rp => rp.RawName)
                .Take(take)
                .ToListAsync(ct);
        }
    }
}
