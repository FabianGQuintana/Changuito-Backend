using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IRetailRepository : IGenericRepository<Retail>
    {
        // Búsqueda filtrada opcional por nombre y/o zona
        Task<IEnumerable<Retail>> SearchAsync(
            string? name,
            string? zone,
            CancellationToken ct = default);

        // Comercios según su fuente de datos (ej. API, Scraping, Manual)
        Task<IEnumerable<Retail>> GetByDataSourceAsync(string dataSource, CancellationToken ct = default);

        // Valida que no exista otro comercio con el mismo nombre en la misma zona
        Task<bool> ExistsByNameAndZoneAsync(
            string name,
            string zone,
            Guid? excludeId = null,
            CancellationToken ct = default);

        // Detalle de un comercio con sus horarios (con tracking)
        Task<Retail?> GetByIdWithSchedulesAsync(Guid id, CancellationToken ct = default);

        // Detalle de un comercio con horarios y reseñas (con tracking)
        Task<Retail?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);

        // Listado completo de comercios con sus horarios (solo lectura)
        Task<IEnumerable<Retail>> GetAllWithSchedulesAsync(CancellationToken ct = default);

        // Sucursal según su id en la fuente externa (ej. "SEPA:10-3-561"), con tracking
        Task<Retail?> GetByExternalIdAsync(string externalId, CancellationToken ct = default);
    }
}