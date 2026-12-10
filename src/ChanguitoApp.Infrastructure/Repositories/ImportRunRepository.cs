using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ImportRunRepository : GenericRepository<ImportRun>, IImportRunRepository
    {
        public ImportRunRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<IEnumerable<ImportRun>> GetLatestAsync(int take, CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .OrderByDescending(r => r.StartedAt)
                .Take(take)
                .ToListAsync(ct);
        }

        public async Task<ImportRun?> GetLastSucceededAsync(string source, CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(r => r.Source == source && r.RunStatus == ImportRunStatus.Succeeded)
                .OrderByDescending(r => r.StartedAt)
                .FirstOrDefaultAsync(ct);
        }
    }
}
