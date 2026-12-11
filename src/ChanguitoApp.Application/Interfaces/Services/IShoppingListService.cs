using ChanguitoApp.Application.DTOs.ShoppingList;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IShoppingListService
    {
        Task<ShoppingListResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<ShoppingListResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<ShoppingListResponseDto> CreateAsync(CreateShoppingListDto dto, CancellationToken ct = default);
        Task<ShoppingListResponseDto> UpdateAsync(Guid id, UpdateShoppingListDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
