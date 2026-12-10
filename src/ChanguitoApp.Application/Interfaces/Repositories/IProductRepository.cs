using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IProductRepository : IGenericRepository<Product>
    {
        // Buscador de catálogo con filtros opcionales (RF-07)
        Task<IEnumerable<Product>> SearchAsync(
            string? name,
            string? brand,
            Guid? categoryId,
            CancellationToken ct = default);

        // Todos los productos pertenecientes a una categoría
        Task<IEnumerable<Product>> GetByCategoryAsync(Guid categoryId, CancellationToken ct = default);

        // Valida que no exista otro producto con el mismo nombre y marca
        Task<bool> ExistsByNameAndBrandAsync(
            string name,
            string brand,
            Guid? excludeId = null,
            CancellationToken ct = default);

        // Detalle de un producto con su categoría (con tracking)
        Task<Product?> GetByIdWithCategoryAsync(Guid id, CancellationToken ct = default);

        // Listado completo de productos con su categoría (solo lectura)
        Task<IEnumerable<Product>> GetAllWithCategoryAsync(CancellationToken ct = default);
    }
}