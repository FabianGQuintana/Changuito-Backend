namespace ChanguitoApp.Application.Interfaces.Security
{
    /// <summary>
    /// Resultado de generar un refresh token: el valor en claro (solo para devolver al cliente),
    /// su hash SHA-256 (único dato que se persiste en la DB) y su expiración UTC.
    /// </summary>
    public sealed record RefreshTokenResult(string RawToken, string TokenHash, DateTime ExpiresAtUtc);

    /// <summary>
    /// Genera y hashea refresh tokens criptográficamente seguros.
    /// </summary>
    public interface IRefreshTokenGenerator
    {
        RefreshTokenResult GenerateToken();
        string HashToken(string rawToken);
    }
}
