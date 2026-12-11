using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class ScheduleRepository : GenericRepository<Schedule>, IScheduleRepository
    {
        public ScheduleRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas por atributos

        public async Task<IEnumerable<Schedule>> GetByRetailIdAsync(Guid retailId, CancellationToken ct = default)
        {
            var schedules = await _dbSet
                .AsNoTracking()
                .Where(s => s.RetailId == retailId)
                .OrderBy(s => s.Opening)
                .ToListAsync(ct);

            // Day se guarda como texto en PostgreSQL; ordenarlo acá respeta el orden real de la semana
            return schedules.OrderBy(s => s.Day).ThenBy(s => s.Opening);
        }

        public async Task<IEnumerable<Schedule>> GetByRetailIdAndDayAsync(
            Guid retailId,
            DayOfWeek day,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(s => s.RetailId == retailId && s.Day == day)
                .OrderBy(s => s.Opening)
                .ToListAsync(ct);
        }

        public async Task<bool> ExistsOverlapAsync(
            Guid retailId,
            DayOfWeek day,
            TimeOnly opening,
            TimeOnly closing,
            Guid? excludeId = null,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AnyAsync(s => s.RetailId == retailId
                               && s.Day == day
                               && s.Opening < closing
                               && opening < s.Closing
                               && (excludeId == null || s.Id != excludeId), ct);
        }

        #endregion

        #region Consultas con relaciones

        public async Task<Schedule?> GetByIdWithRetailAsync(Guid id, CancellationToken ct = default)
        {
            return await _dbSet
                .Include(s => s.Retail)
                .FirstOrDefaultAsync(s => s.Id == id, ct);
        }

        #endregion
    }
}