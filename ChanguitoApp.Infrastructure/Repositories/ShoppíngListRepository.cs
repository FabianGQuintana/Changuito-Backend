using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ShoppingListRepository : GenericRepository<ShoppingList>, IShoppingListRepository
    {
        public ShoppingListRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<ShoppingList>> GetByUserAsync(Guid userId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync(ct);

        // Valida que la lista sea del usuario (evita que alguien acceda a listas ajenas)
        public async Task<ShoppingList?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId, ct);

        public async Task<ShoppingList?> GetByIdWithItemsAsync(Guid id, Guid userId, CancellationToken ct = default)
            => await _dbSet
                .Include(l => l.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId, ct);

        public async Task<bool> NameExistsForUserAsync(Guid userId, string name, Guid? excludeId = null, CancellationToken ct = default)
        {
            var normalized = name.Trim().ToLower();
            return await _dbSet.AnyAsync(l => l.UserId == userId
                && l.NameList.ToLower() == normalized
                && (excludeId == null || l.Id != excludeId), ct);
        }
    }

}
