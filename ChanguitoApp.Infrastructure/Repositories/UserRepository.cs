using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        {
            var normalized = email.Trim().ToLower();
            return await _dbSet
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, ct);
        }

        public async Task<User?> GetByIdWithRoleAsync(Guid id, CancellationToken ct = default)
            => await _dbSet
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == id, ct);

        public async Task<IEnumerable<User>> GetAllWithRoleAsync(CancellationToken ct = default)
            => await _dbSet
                .AsNoTracking()
                .Include(u => u.Role)
                .ToListAsync(ct);

        public async Task<IEnumerable<User>> GetByRoleAsync(Guid roleId, CancellationToken ct = default)
            => await _dbSet
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.RoleId == roleId)
                .ToListAsync(ct);

        public async Task<bool> EmailExistsAsync(string email, Guid? excludeUserId = null, CancellationToken ct = default)
        {
            var normalized = email.Trim().ToLower();
            return await _dbSet
                .IgnoreQueryFilters() // incluye borrados: el índice único también los cuenta
                .AnyAsync(u => u.Email.ToLower() == normalized
                            && (excludeUserId == null || u.Id != excludeUserId), ct);
        }

        public async Task<IEnumerable<User>> GetByNameAsync(string name, CancellationToken ct = default)
        {
            var pattern = $"%{name.Trim()}%";
            return await _dbSet
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => EF.Functions.ILike(u.Name, pattern))
                .ToListAsync(ct);
        }
         
        public async Task<IEnumerable<User>> GetByLastNameAsync(string lastName, CancellationToken ct = default)
        {
            var pattern = $"%{lastName.Trim()}%";
            return await _dbSet
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => EF.Functions.ILike(u.LastName, pattern))
                .ToListAsync(ct);
        }
    }
}