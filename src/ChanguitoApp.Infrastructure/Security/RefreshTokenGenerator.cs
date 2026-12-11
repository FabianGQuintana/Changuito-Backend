using System.Security.Cryptography;
using System.Text;
using ChanguitoApp.Application.Common.Options;
using ChanguitoApp.Application.Interfaces.Security;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Infrastructure.Security
{
    /// <summary>
    /// Genera refresh tokens opacos de 64 bytes (Base64Url) y calcula su hash SHA-256
    /// para almacenamiento seguro en base de datos.
    /// </summary>
    public class RefreshTokenGenerator : IRefreshTokenGenerator
    {
        private const int TokenByteLength = 64;

        private readonly AuthSecurityOptions _options;
        private readonly TimeProvider _timeProvider;

        public RefreshTokenGenerator(
            IOptions<AuthSecurityOptions> options,
            TimeProvider timeProvider)
        {
            _options = options.Value;
            _timeProvider = timeProvider;
        }

        public RefreshTokenResult GenerateToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(TokenByteLength);
            var rawToken = Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');

            var tokenHash = HashToken(rawToken);
            var expiresAtUtc = _timeProvider.GetUtcNow().UtcDateTime.AddDays(_options.RefreshTokenDays);

            return new RefreshTokenResult(rawToken, tokenHash, expiresAtUtc);
        }

        public string HashToken(string rawToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
            return Convert.ToHexStringLower(hashBytes);
        }
    }
}
