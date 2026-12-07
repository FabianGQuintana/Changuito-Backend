using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ProductCustomCategoryRepository : GenericRepository<ProductCustomCategory>, IProductCustomCategoryRepository
    {
        public ProductCustomCategoryRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<ProductCustomCategory>> GetByCategoryAsync(Guid customCategoryId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(pc => pc.Product)
                .Where(pc => pc.CustomCategoryId == customCategoryId)
                .ToListAsync(ct);

        public async Task<IEnumerable<ProductCustomCategory>> GetByProductAsync(Guid productId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(pc => pc.CustomCategory)
                .Where(pc => pc.ProductId == productId)
                .ToListAsync(ct);

        public async Task<ProductCustomCategory?> GetLinkIncludingDeletedAsync(Guid customCategoryId, Guid productId, CancellationToken ct = default)
            => await _dbSet.IgnoreQueryFilters()
                .FirstOrDefaultAsync(pc => pc.CustomCategoryId == customCategoryId && pc.ProductId == productId, ct);

        public async Task<bool> ExistsAsync(Guid customCategoryId, Guid productId, CancellationToken ct = default)
            => await _dbSet.AnyAsync(pc => pc.CustomCategoryId == customCategoryId && pc.ProductId == productId, ct);
    }
}
