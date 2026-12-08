using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class CustomCategoryRepository : GenericRepository<CustomCategory>, ICustomCategoryRepository
    {
        public CustomCategoryRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<CustomCategory>> GetByUserAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.Name)
                .ToListAsync(ct);

        public async Task<CustomCategory?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);

        public async Task<CustomCategory?> GetByIdWithProductsAsync(Guid id, Guid userId, CancellationToken ct = default)
            => await _dbSet
                .Include(c => c.Products)
                    .ThenInclude(pc => pc.Product)
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);

        // Incluye borrados: el índice único (UserId, Name) también los cuenta
        public async Task<bool> NameExistsForUserAsync(Guid userId, string name, Guid? excludeId = null, CancellationToken ct = default)
        {
            var normalized = name.Trim().ToLower();
            return await _dbSet.IgnoreQueryFilters().AnyAsync(c => c.UserId == userId
                && c.Name.ToLower() == normalized
                && (excludeId == null || c.Id != excludeId), ct);
        }
    }
}
