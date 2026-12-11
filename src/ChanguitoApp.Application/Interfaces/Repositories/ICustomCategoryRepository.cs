using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface ICustomCategoryRepository : IGenericRepository<CustomCategory>
    {
        // Todas las categorías personalizadas de un usuario
        Task<IEnumerable<CustomCategory>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

        // Valida que el usuario no tenga otra categoría personalizada con el mismo nombre
        Task<bool> ExistsByNameForUserAsync(
            Guid userId,
            string name,
            Guid? excludeId = null,
            CancellationToken ct = default);

        // Verifica que una categoría personalizada pertenezca al usuario (seguridad en Service)
        Task<bool> BelongsToUserAsync(Guid id, Guid userId, CancellationToken ct = default);

        // Detalle de una categoría personalizada con sus productos (con tracking)
        Task<CustomCategory?> GetByIdWithProductsAsync(Guid id, CancellationToken ct = default);

        // Todas las categorías personalizadas de un usuario con sus productos (solo lectura)
        Task<IEnumerable<CustomCategory>> GetByUserIdWithProductsAsync(Guid userId, CancellationToken ct = default);
    }
}