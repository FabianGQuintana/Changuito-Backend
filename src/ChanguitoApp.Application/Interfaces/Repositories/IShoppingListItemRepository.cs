using ChanguitoApp.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IShoppingListItemRepository : IGenericRepository<ShoppingListItem>
    {
        Task<IEnumerable<ShoppingListItem>> GetByListAsync(Guid shoppingListId, CancellationToken ct = default);
        Task<ShoppingListItem?> GetByListAndProductAsync(Guid shoppingListId, Guid productId, CancellationToken ct = default);
        Task<ShoppingListItem?> GetByIdWithProductAsync(Guid id, CancellationToken ct = default);
    }
}
