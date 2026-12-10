using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Security
{
    /// <summary>
    /// Token de acceso generado junto con su fecha de expiración UTC.
    /// </summary>
    public sealed record JwtTokenResult(string AccessToken, DateTime ExpiresAt);

    /// <summary>
    /// Generación de access tokens JWT para un usuario autenticado.
    /// </summary>
    public interface IJwtTokenGenerator
    {
        JwtTokenResult GenerateToken(User user);
    }
}
