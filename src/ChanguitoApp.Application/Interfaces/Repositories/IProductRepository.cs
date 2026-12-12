using ChanguitoApp.Application.Import;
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

        // Producto activo con ese código de barras (con tracking)
        Task<Product?> GetByEanAsync(string ean, CancellationToken ct = default);

        // Índice EAN -> Id de todos los productos activos con código (para el matching de las cargas)
        Task<Dictionary<string, Guid>> GetEanIndexAsync(CancellationToken ct = default);

        // Productos activos sin EAN, con los datos mínimos para el matching por texto
        Task<List<ProductMatchCandidate>> GetCandidatesWithoutEanAsync(CancellationToken ct = default);

        // Listado filtrado proyectado a DTO (GET /api/products con filtros)
        Task<List<TDto>> SearchProjectedAsync<TDto>(
            ProductFilter filter,
            System.Linq.Expressions.Expression<Func<Product, TDto>> selector,
            CancellationToken ct = default);

        // Cantidad de productos que cumplen el filtro
        Task<int> CountAsync(ProductFilter filter, CancellationToken ct = default);

        // Cambia la categoría de todos los productos del filtro en una sola sentencia SQL
        Task<int> UpdateCategoryAsync(
            ProductFilter filter,
            Guid categoryId,
            string? modifiedBy,
            CancellationToken ct = default);

        // Id, nombre y marca de los productos de una categoría (para re-clasificarlos por reglas)
        Task<List<ProductClassificationCandidate>> GetClassificationCandidatesAsync(
            Guid categoryId,
            CancellationToken ct = default);

        // Nombre, marca y categoría de los productos categorizados (para aprender marcas y palabras)
        Task<List<ProductCategorySample>> GetCategorizedSamplesAsync(
            Guid excludeCategoryId,
            CancellationToken ct = default);

        // Cantidad de productos por marca y categoría, sin contar una categoría (para inferir por marca)
        Task<List<BrandCategoryCount>> GetBrandCategoryCountsAsync(
            Guid excludeCategoryId,
            CancellationToken ct = default);
    }
}