using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class AddressRepository : GenericRepository<Address>, IAddressRepository
    {
        public AddressRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas base (privadas)

        private IQueryable<Address> GetWithRetailQuery()
        {
            return _dbSet.Include(a => a.Retail);
        }

        #endregion

        #region Consultas por atributos

        public async Task<IEnumerable<Address>> GetByRetailIdAsync(Guid retailId, CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(a => a.RetailId == retailId)
                .OrderBy(a => a.StreetName)
                .ThenBy(a => a.RetailNumberStreet)
                .ToListAsync(ct);
        }

        public async Task<bool> ExistsForRetailAsync(
            Guid retailId,
            string streetName,
            int streetNumber,
            Guid? excludeId = null,
            CancellationToken ct = default)
        {
            return await _dbSet
                .AnyAsync(a => a.RetailId == retailId
                               && EF.Functions.ILike(a.StreetName, streetName)
                               && a.RetailNumberStreet == streetNumber
                               && (excludeId == null || a.Id != excludeId), ct);
        }

        #endregion

        #region Consultas con relaciones

        public async Task<Address?> GetByIdWithRetailAsync(Guid id, CancellationToken ct = default)
        {
            return await GetWithRetailQuery()
                .FirstOrDefaultAsync(a => a.Id == id, ct);
        }

        public async Task<IEnumerable<Address>> GetAllWithRetailAsync(CancellationToken ct = default)
        {
            return await GetWithRetailQuery()
                .AsNoTracking()
                .OrderBy(a => a.Retail.Name)
                .ThenBy(a => a.StreetName)
                .ToListAsync(ct);
        }

        #endregion
    }
}