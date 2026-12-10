using ChanguitoApp.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IShoppingListRepository : IGenericRepository<ShoppingList>
    {
        Task<IEnumerable<ShoppingList>> GetByUserAsync(Guid userId, CancellationToken ct = default);
        Task<ShoppingList?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct = default);
        Task<ShoppingList?> GetByIdWithItemsAsync(Guid id, Guid userId, CancellationToken ct = default);
        Task<bool> NameExistsForUserAsync(Guid userId, string name, Guid? excludeId = null, CancellationToken ct = default);
    }
}
