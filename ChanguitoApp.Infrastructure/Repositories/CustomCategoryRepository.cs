using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class CustomCategoryRepository : GenericRepository<CustomCategory>, ICustomCategoryRepository
    {
        public CustomCategoryRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas base (privadas)

        private IQueryable<CustomCategory> GetWithProductsQuery()
        {
            return _dbSet
                .Include(cc => cc.Products)
                    .ThenInclude(pcc => pcc.Product);
        }

        #endregion

        #region Consultas por atributos

        public async Task<IEnumerable<CustomCategory>> GetByUserIdAsync(
            Guid userId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(cc => cc.UserId == userId)
                .OrderBy(cc => cc.Name)
                .ToListAsync(ct);
        }

        // IgnoreQueryFilters: el índice único (UserId, Name) en la DB también incluye registros borrados
        public async Task<bool> ExistsByNameForUserAsync(
            Guid userId,
            string name,
            Guid? excludeId = null,
            CancellationToken ct = default)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .AnyAsync(cc => cc.UserId == userId
                                && EF.Functions.ILike(cc.Name, name)
                                && (excludeId == null || cc.Id != excludeId), ct);
        }

        public async Task<bool> BelongsToUserAsync(
            Guid id,
            Guid userId,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AnyAsync(cc => cc.Id == id && cc.UserId == userId, ct);
        }

        #endregion

        #region Consultas con relaciones

        public async Task<CustomCategory?> GetByIdWithProductsAsync(
            Guid id,
            CancellationToken ct = default)
        {
            return await GetWithProductsQuery()
                .FirstOrDefaultAsync(cc => cc.Id == id, ct);
        }

        public async Task<IEnumerable<CustomCategory>> GetByUserIdWithProductsAsync(
            Guid userId,
            CancellationToken ct = default)
        {
            return await GetWithProductsQuery()
                .AsNoTracking()
                .Where(cc => cc.UserId == userId)
                .OrderBy(cc => cc.Name)
                .ToListAsync(ct);
        }

        #endregion
    }
}