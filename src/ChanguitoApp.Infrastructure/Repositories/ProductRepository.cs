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

        #region Filtros y operaciones masivas

        public async Task<List<TDto>> SearchProjectedAsync<TDto>(
            ProductFilter filter,
            System.Linq.Expressions.Expression<Func<Product, TDto>> selector,
            CancellationToken ct = default)
        {
            return await ApplyFilter(_dbSet.AsNoTracking(), filter)
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Brand)
                .Select(selector)
                .ToListAsync(ct);
        }

        public async Task<int> CountAsync(ProductFilter filter, CancellationToken ct = default)
            => await ApplyFilter(_dbSet.AsNoTracking(), filter).CountAsync(ct);

        public async Task<int> UpdateCategoryAsync(
            ProductFilter filter,
            Guid categoryId,
            string? modifiedBy,
            CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            // ExecuteUpdate no pasa por SaveChanges: la auditoría se completa acá
            return await ApplyFilter(_dbSet, filter)
                .Where(p => p.CategoryId != categoryId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.CategoryId, categoryId)
                    .SetProperty(p => p.LastModifiedAt, now)
                    .SetProperty(p => p.LastModifiedBy, modifiedBy), ct);
        }

        public async Task<List<ProductClassificationCandidate>> GetClassificationCandidatesAsync(
            Guid categoryId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(p => p.CategoryId == categoryId)
                .Select(p => new ProductClassificationCandidate(p.Id, p.Name, p.Brand))
                .ToListAsync(ct);
        }

        public async Task<List<ProductCategorySample>> GetCategorizedSamplesAsync(
            Guid excludeCategoryId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(p => p.CategoryId != excludeCategoryId)
                .Select(p => new ProductCategorySample(p.Name, p.Brand, p.Category.Name))
                .ToListAsync(ct);
        }

        public async Task<List<BrandCategoryCount>> GetBrandCategoryCountsAsync(
            Guid excludeCategoryId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(p => p.CategoryId != excludeCategoryId)
                .GroupBy(p => new { p.Brand, CategoryName = p.Category.Name })
                .Select(g => new BrandCategoryCount(g.Key.Brand, g.Key.CategoryName, g.Count()))
                .ToListAsync(ct);
        }

        private static IQueryable<Product> ApplyFilter(IQueryable<Product> query, ProductFilter filter)
        {
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.Trim();
                var pattern = $"%{EscapeLike(search)}%";
                query = query.Where(p => EF.Functions.ILike(p.Name, pattern, "\\") || p.Ean == search);
            }

            if (!string.IsNullOrWhiteSpace(filter.Brand))
            {
                var pattern = $"%{EscapeLike(filter.Brand.Trim())}%";
                query = query.Where(p => EF.Functions.ILike(p.Brand, pattern, "\\"));
            }

            if (filter.CategoryId.HasValue)
            {
                var categoryId = filter.CategoryId.Value;
                query = query.Where(p => p.CategoryId == categoryId);
            }

            if (filter.Ids is { Count: > 0 })
            {
                var ids = filter.Ids.ToList();
                query = query.Where(p => ids.Contains(p.Id));
            }

            return query;
        }

        // Evita que '%' o '_' escritos por el usuario actúen como comodines
        private static string EscapeLike(string value)
            => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

        #endregion
    }
}