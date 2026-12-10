using ChanguitoApp.Application.DTOs.ShoppingListItem;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IShoppingListItemService
    {
        Task<ShoppingListItemResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ShoppingListItemResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<List<ShoppingListItemResponseDto>> GetByListAsync(Guid shoppingListId, CancellationToken ct = default);
        Task<ShoppingListItemResponseDto> CreateAsync(CreateShoppingListItemDto dto, CancellationToken ct = default);
        Task<ShoppingListItemResponseDto> UpdateAsync(Guid id, UpdateShoppingListItemDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
