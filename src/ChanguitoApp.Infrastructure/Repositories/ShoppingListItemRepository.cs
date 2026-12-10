using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ShoppingListItemRepository : GenericRepository<ShoppingListItem>, IShoppingListItemRepository
    {
        public ShoppingListItemRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<ShoppingListItem>> GetByListAsync(Guid shoppingListId, CancellationToken ct = default)
            => await _dbSet.AsNoTracking()
                .Include(i => i.Product)
                .Where(i => i.ShoppingListId == shoppingListId)
                .ToListAsync(ct);

        // Para no duplicar un producto en la misma lista: si existe, se suma la cantidad
        public async Task<ShoppingListItem?> GetByListAndProductAsync(Guid shoppingListId, Guid productId, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(i => i.ShoppingListId == shoppingListId && i.ProductId == productId, ct);

        public async Task<ShoppingListItem?> GetByIdWithProductAsync(Guid id, CancellationToken ct = default)
            => await _dbSet.Include(i => i.Product).FirstOrDefaultAsync(i => i.Id == id, ct);
    }
}
