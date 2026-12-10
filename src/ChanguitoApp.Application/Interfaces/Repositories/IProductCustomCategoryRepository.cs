using ChanguitoApp.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IProductCustomCategoryRepository : IGenericRepository<ProductCustomCategory>
    {
        // Productos de una categoría personalizada
        Task<IEnumerable<ProductCustomCategory>> GetByCategoryAsync(Guid customCategoryId, CancellationToken ct = default);

        // Categorías personalizadas a las que pertenece un producto
        Task<IEnumerable<ProductCustomCategory>> GetByProductAsync(Guid productId, CancellationToken ct = default);

        // Busca la relación, INCLUYENDO las borradas (para poder restaurarla)
        Task<ProductCustomCategory?> GetLinkIncludingDeletedAsync(Guid customCategoryId, Guid productId, CancellationToken ct = default);

        // ¿El producto ya está en la categoría? (solo relaciones activas)
        Task<bool> ExistsAsync(Guid customCategoryId, Guid productId, CancellationToken ct = default);
    }
}
