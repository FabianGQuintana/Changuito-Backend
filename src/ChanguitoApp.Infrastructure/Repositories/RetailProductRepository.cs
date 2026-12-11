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

        public async Task<HashSet<(Guid RetailId, Guid ProductId)>> GetDiscontinuedPairsAsync(
            IEnumerable<Guid> productIds,
            CancellationToken ct = default)
        {
            var ids = productIds.Distinct().ToList();
            if (ids.Count == 0) return new();

            var rows = await _dbSet
                .AsNoTracking()
                .Where(rp => rp.ProductId != null && ids.Contains(rp.ProductId.Value))
                .Select(rp => new { rp.RetailId, ProductId = rp.ProductId!.Value, rp.LastSeenAt })
                .ToListAsync(ct);

            if (rows.Count == 0) return new();

            var retailIds = rows.Select(r => r.RetailId).Distinct().ToList();

            // Fecha de la última carga que trajo a cada comercio
            var lastSeenByRetail = await _dbSet
                .AsNoTracking()
                .Where(rp => retailIds.Contains(rp.RetailId))
                .GroupBy(rp => rp.RetailId)
                .Select(g => new { RetailId = g.Key, Last = g.Max(rp => rp.LastSeenAt) })
                .ToDictionaryAsync(x => x.RetailId, x => x.Last, ct);

            // Margen de una hora: todas las filas de una misma carga tienen casi la misma marca
            return rows
                .Where(r => lastSeenByRetail.TryGetValue(r.RetailId, out var last) && r.LastSeenAt < last.AddHours(-1))
                .Select(r => (r.RetailId, r.ProductId))
                .ToHashSet();
        }
    }
}
