using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IImportRunRepository : IGenericRepository<ImportRun>
    {
        // Últimas corridas, de la más nueva a la más vieja (solo lectura)
        Task<IEnumerable<ImportRun>> GetLatestAsync(int take, CancellationToken ct = default);

        // Última corrida exitosa de una fuente (para detectar caídas bruscas de filas)
        Task<ImportRun?> GetLastSucceededAsync(string source, CancellationToken ct = default);
    }
}
