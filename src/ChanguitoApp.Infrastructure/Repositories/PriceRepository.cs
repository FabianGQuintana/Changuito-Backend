using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class PriceRepository : GenericRepository<Price>, IPriceRepository
    {
        public PriceRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas base (privadas)

        private IQueryable<Price> GetWithDetailsQuery()
        {
            return _dbSet
                .Include(p => p.Product)
                .Include(p => p.Retail);
        }

        #endregion

        #region Consultas de historial y últimos precios

        public async Task<Price?> GetLatestAsync(
            Guid productId,
            Guid retailId,
            CancellationToken ct = default)
        {
            return await GetWithDetailsQuery()
                .AsNoTracking()
                .Where(p => p.ProductId == productId && p.RetailId == retailId)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<IEnumerable<Price>> GetHistoryAsync(
            Guid productId,
            Guid retailId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(p => p.ProductId == productId && p.RetailId == retailId)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .ToListAsync(ct);
        }

        public async Task<IEnumerable<Price>> GetLatestByProductAsync(
            Guid productId,
            CancellationToken ct = default)
        {
            // Primero obtiene los IDs del último precio por comercio (evita conflictos de Include + GroupBy en EF Core)
            var latestIds = await _dbSet
                .AsNoTracking()
                .Where(p => p.ProductId == productId)
                .GroupBy(p => p.RetailId)
                .Select(g => g.OrderByDescending(p => p.CreatedAt)
                              .ThenByDescending(p => p.Id)
                              .Select(p => p.Id)
                              .First())
                .ToListAsync(ct);

            if (latestIds.Count == 0)
                return Enumerable.Empty<Price>();

            return await GetWithDetailsQuery()
                .AsNoTracking()
                .Where(p => latestIds.Contains(p.Id))
                .OrderBy(p => p.Value)
                .ToListAsync(ct);
        }

        public async Task<IEnumerable<Price>> GetLatestByProductsAsync(
            IEnumerable<Guid> productIds,
            CancellationToken ct = default)
        {
            var idList = productIds.Distinct().ToList();
            if (idList.Count == 0)
                return Enumerable.Empty<Price>();

            var latestIds = await _dbSet
                .AsNoTracking()
                .Where(p => idList.Contains(p.ProductId))
                .GroupBy(p => new { p.ProductId, p.RetailId })
                .Select(g => g.OrderByDescending(p => p.CreatedAt)
                              .ThenByDescending(p => p.Id)
                              .Select(p => p.Id)
                              .First())
                .ToListAsync(ct);

            if (latestIds.Count == 0)
                return Enumerable.Empty<Price>();

            return await GetWithDetailsQuery()
                .AsNoTracking()
                .Where(p => latestIds.Contains(p.Id))
                .OrderBy(p => p.Retail.Name)
                .ThenBy(p => p.Product.Name)
                .ToListAsync(ct);
        }

        #endregion

        #region Consultas con relaciones

        public async Task<Price?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
        {
            return await GetWithDetailsQuery()
                .FirstOrDefaultAsync(p => p.Id == id, ct);
        }

        #endregion

        #region Consultas para cargas automáticas

        public async Task<IEnumerable<Price>> GetLatestByRetailAsync(Guid retailId, CancellationToken ct = default)
        {
            var latestIds = await _dbSet
                .AsNoTracking()
                .Where(p => p.RetailId == retailId)
                .GroupBy(p => p.ProductId)
                .Select(g => g.OrderByDescending(p => p.CreatedAt)
                              .ThenByDescending(p => p.Id)
                              .Select(p => p.Id)
                              .First())
                .ToListAsync(ct);

            if (latestIds.Count == 0)
                return Enumerable.Empty<Price>();

            return await _dbSet
                .AsNoTracking()
                .Where(p => latestIds.Contains(p.Id))
                .ToListAsync(ct);
        }

        #endregion
    }
}