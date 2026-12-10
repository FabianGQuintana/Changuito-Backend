using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas base (privadas)

        private IQueryable<Product> GetWithCategoryQuery()
        {
            return _dbSet.Include(p => p.Category);
        }

        #endregion

        #region Consultas por atributos

        public async Task<IEnumerable<Product>> SearchAsync(
            string? name,
            string? brand,
            Guid? categoryId,
            CancellationToken ct = default)
        {
            var query = GetWithCategoryQuery().AsNoTracking();

            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(p => EF.Functions.ILike(p.Name, $"%{name}%"));

            if (!string.IsNullOrWhiteSpace(brand))
                query = query.Where(p => EF.Functions.ILike(p.Brand, $"%{brand}%"));

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            return await query
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Brand)
                .ToListAsync(ct);
        }

        public async Task<IEnumerable<Product>> GetByCategoryAsync(
            Guid categoryId,
            CancellationToken ct = default)
        {
            return await GetWithCategoryQuery()
                .AsNoTracking()
                .Where(p => p.CategoryId == categoryId)
                .OrderBy(p => p.Name)
                .ToListAsync(ct);
        }

        public async Task<bool> ExistsByNameAndBrandAsync(
            string name,
            string brand,
            Guid? excludeId = null,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AnyAsync(p => EF.Functions.ILike(p.Name, name)
                               && EF.Functions.ILike(p.Brand, brand)
                               && (excludeId == null || p.Id != excludeId), ct);
        }

        #endregion

        #region Consultas con relaciones

        public async Task<Product?> GetByIdWithCategoryAsync(Guid id, CancellationToken ct = default)
        {
            return await GetWithCategoryQuery()
                .FirstOrDefaultAsync(p => p.Id == id, ct);
        }

        public async Task<IEnumerable<Product>> GetAllWithCategoryAsync(CancellationToken ct = default)
        {
            return await GetWithCategoryQuery()
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ToListAsync(ct);
        }

        #endregion

        #region Consultas para cargas automáticas

        public async Task<Product?> GetByEanAsync(string ean, CancellationToken ct = default)
        {
            return await _dbSet.FirstOrDefaultAsync(p => p.Ean == ean, ct);
        }

        public async Task<Dictionary<string, Guid>> GetEanIndexAsync(CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(p => p.Ean != null)
                .ToDictionaryAsync(p => p.Ean!, p => p.Id, ct);
        }

        public async Task<List<ProductMatchCandidate>> GetCandidatesWithoutEanAsync(CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(p => p.Ean == null)
                .Select(p => new ProductMatchCandidate(p.Id, p.Name, p.Brand, p.UnitOfMeasurement))
                .ToListAsync(ct);
        }

        #endregion
    }
}