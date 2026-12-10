using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IAddressRepository : IGenericRepository<Address>
    {
        // Todas las direcciones de un comercio puntual
        Task<IEnumerable<Address>> GetByRetailIdAsync(Guid retailId, CancellationToken ct = default);

        // Detalle de una dirección con su comercio (con tracking)
        Task<Address?> GetByIdWithRetailAsync(Guid id, CancellationToken ct = default);

        // Listado completo de direcciones con su comercio (útil para el mapa)
        Task<IEnumerable<Address>> GetAllWithRetailAsync(CancellationToken ct = default);

        // Valida que no se repita la misma calle y altura para un mismo comercio
        Task<bool> ExistsForRetailAsync(
            Guid retailId,
            string streetName,
            int streetNumber,
            Guid? excludeId = null,
            CancellationToken ct = default);
    }
}