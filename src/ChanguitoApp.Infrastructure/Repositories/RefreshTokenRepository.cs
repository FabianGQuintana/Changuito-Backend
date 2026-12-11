using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
    {
        public RefreshTokenRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default)
        {
            return await _dbSet
                .Include(rt => rt.User)
                    .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);
        }

        public async Task<List<RefreshToken>> GetActiveByUserIdAsync(
            Guid userId,
            DateTime utcNow,
            CancellationToken ct = default)
        {
            return await _dbSet
                .Where(rt => rt.UserId == userId
                             && rt.RevokedAtUtc == null
                             && rt.ExpiresAtUtc > utcNow)
                .ToListAsync(ct);
        }
    }
}
