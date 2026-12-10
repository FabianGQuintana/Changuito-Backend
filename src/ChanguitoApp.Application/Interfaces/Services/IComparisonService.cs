using ChanguitoApp.Application.DTOs.Comparison;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IComparisonService
    {
        /// <summary>Compara una lista guardada. Solo su dueño o un Admin.</summary>
        Task<ComparisonResultDto> CompareShoppingListAsync(Guid shoppingListId, CancellationToken ct = default);

        /// <summary>Compara una lista armada en el momento, sin guardarla. No requiere sesión.</summary>
        Task<ComparisonResultDto> CompareAsync(CompareListDto dto, CancellationToken ct = default);
    }
}
