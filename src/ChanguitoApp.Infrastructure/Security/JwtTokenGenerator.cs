using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ChanguitoApp.Infrastructure.Security
{
    /// <summary>
    /// Genera access tokens JWT firmados con HS256.
    /// Claims: sub, email, role y jti.
    /// </summary>
    public class JwtTokenGenerator : IJwtTokenGenerator
    {
        private readonly JwtSettings _settings;
        private readonly TimeProvider _timeProvider;

        public JwtTokenGenerator(IOptions<JwtSettings> options, TimeProvider timeProvider)
        {
            _settings = options.Value;
            _timeProvider = timeProvider;
        }

        public JwtTokenResult GenerateToken(User user)
        {
            ArgumentNullException.ThrowIfNull(user);

            var role = user.Role?.NameRol.ToString()
                ?? throw new InvalidOperationException("El usuario debe tener un rol cargado para generar el token.");

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expiresAt = now.AddMinutes(_settings.AccessTokenMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new(ClaimTypes.Role, role),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
            var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: credentials);

            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
            return new JwtTokenResult(accessToken, expiresAt);
        }
    }
}
