using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class RetailRepository : GenericRepository<Retail>, IRetailRepository
    {
        public RetailRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas base (privadas)

        private IQueryable<Retail> GetWithSchedulesQuery()
        {
            return _dbSet.Include(r => r.Schedules);
        }

        private IQueryable<Retail> GetWithDetailsQuery()
        {
            return _dbSet
                .Include(r => r.Schedules)
                .Include(r => r.Reviews)
                .AsSplitQuery(); // Evita producto cartesiano al incluir dos colecciones
        }

        #endregion

        #region Consultas por atributos

        public async Task<IEnumerable<Retail>> SearchAsync(
            string? name,
            string? zone,
            CancellationToken ct = default)
        {
            var query = _dbSet.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(r => EF.Functions.ILike(r.Name, $"%{name}%"));

            if (!string.IsNullOrWhiteSpace(zone))
                query = query.Where(r => EF.Functions.ILike(r.Zone, $"%{zone}%"));

            return await query
                .OrderBy(r => r.Name)
                .ToListAsync(ct);
        }

        public async Task<IEnumerable<Retail>> GetByDataSourceAsync(
            string dataSource,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(r => r.DataSource != null && EF.Functions.ILike(r.DataSource, dataSource))
                .OrderBy(r => r.Name)
                .ToListAsync(ct);
        }

        public async Task<bool> ExistsByNameAndZoneAsync(
            string name,
            string zone,
            Guid? excludeId = null,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AnyAsync(r => EF.Functions.ILike(r.Name, name)
                               && EF.Functions.ILike(r.Zone, zone)
                               && (excludeId == null || r.Id != excludeId), ct);
        }

        #endregion

        #region Consultas con relaciones

        public async Task<Retail?> GetByIdWithSchedulesAsync(Guid id, CancellationToken ct = default)
        {
            return await GetWithSchedulesQuery()
                .FirstOrDefaultAsync(r => r.Id == id, ct);
        }

        public async Task<Retail?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
        {
            return await GetWithDetailsQuery()
                .FirstOrDefaultAsync(r => r.Id == id, ct);
        }

        public async Task<IEnumerable<Retail>> GetAllWithSchedulesAsync(CancellationToken ct = default)
        {
            return await GetWithSchedulesQuery()
                .AsNoTracking()
                .OrderBy(r => r.Name)
                .ToListAsync(ct);
        }

        #endregion

        #region Consultas para cargas automáticas

        public async Task<Retail?> GetByExternalIdAsync(string externalId, CancellationToken ct = default)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.ExternalId == externalId, ct);
        }

        #endregion
    }
}