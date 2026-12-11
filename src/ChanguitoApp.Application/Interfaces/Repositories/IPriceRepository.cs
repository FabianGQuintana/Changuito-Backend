using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IPriceRepository : IGenericRepository<Price>
    {
        // Último precio registrado de un producto en un comercio puntual
        Task<Price?> GetLatestAsync(Guid productId, Guid retailId, CancellationToken ct = default);

        // Historial completo de precios de un producto en un comercio (del más nuevo al más viejo)
        Task<IEnumerable<Price>> GetHistoryAsync(Guid productId, Guid retailId, CancellationToken ct = default);

        // Último precio de un producto en cada comercio (ordenado del más barato al más caro)
        Task<IEnumerable<Price>> GetLatestByProductAsync(Guid productId, CancellationToken ct = default);

        // Último precio de una lista de productos por comercio (base para el comparador de listas)
        Task<IEnumerable<Price>> GetLatestByProductsAsync(
            IEnumerable<Guid> productIds,
            CancellationToken ct = default);

        // Detalle de un precio con producto y comercio (con tracking)
        Task<Price?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);

        // Último precio de cada producto en un comercio (sin includes), para comparar en las cargas
        Task<IEnumerable<Price>> GetLatestByRetailAsync(Guid retailId, CancellationToken ct = default);
    }
}