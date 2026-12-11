using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
    {
        // Busca un refresh token por su hash SHA-256 cargando el usuario y su rol (con tracking)
        Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default);

        // Todos los refresh tokens activos (no revocados y no expirados) de un usuario (con tracking)
        Task<List<RefreshToken>> GetActiveByUserIdAsync(
            Guid userId,
            DateTime utcNow,
            CancellationToken ct = default);
    }
}
