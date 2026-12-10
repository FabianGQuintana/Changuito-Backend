using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IRetailProductRepository : IGenericRepository<RetailProduct>
    {
        // Producto externo de un comercio por su id en la fuente (con tracking)
        Task<RetailProduct?> GetByExternalIdAsync(Guid retailId, string externalId, CancellationToken ct = default);

        // Todos los productos externos de un comercio (con tracking: la carga actualiza LastSeenAt y ProductId)
        Task<List<RetailProduct>> GetByRetailAsync(Guid retailId, CancellationToken ct = default);

        // Productos externos sin asociar a un Product, para que el admin los resuelva (solo lectura)
        Task<IEnumerable<RetailProduct>> GetUnmatchedAsync(Guid? retailId, int take, CancellationToken ct = default);

        // Pares (comercio, producto) que el comercio dejó de informar: no aparecieron en la última
        // carga que incluyó a ese comercio. Sirve para no ofrecer productos sin stock en la comparación.
        Task<HashSet<(Guid RetailId, Guid ProductId)>> GetDiscontinuedPairsAsync(
            IEnumerable<Guid> productIds,
            CancellationToken ct = default);
    }
}
