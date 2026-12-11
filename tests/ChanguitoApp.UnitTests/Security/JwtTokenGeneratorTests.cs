using System.IdentityModel.Tokens.Jwt;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.UnitTests.Security
{
    public class JwtTokenGeneratorTests
    {
        private static readonly DateTimeOffset Now =
            new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        private static JwtSettings BuildSettings(int minutes = 30) => new()
        {
            Issuer = "changuito-tests",
            Audience = "changuito-tests",
            SecretKey = new string('k', 64),
            AccessTokenMinutes = minutes
        };

        private static User BuildUser(UserRole? role = UserRole.Admin) => new()
        {
            Name = "Ana",
            LastName = "Pérez",
            Email = "ana@example.com",
            PasswordHash = "hash",
            RoleId = Guid.NewGuid(),
            Role = role is null ? null! : new Role { NameRol = role.Value }
        };

        [Fact]
        public void GenerateToken_IncluyeIssuerAudienceYExpiracion()
        {
            var settings = BuildSettings(minutes: 30);
            var generator = new JwtTokenGenerator(
                Options.Create(settings),
                new FixedTimeProvider(Now));

            var result = generator.GenerateToken(BuildUser());

            var token = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);

            Assert.Equal(settings.Issuer, token.Issuer);
            Assert.Contains(settings.Audience, token.Audiences);
            Assert.Equal(Now.UtcDateTime.AddMinutes(30), result.ExpiresAt);
            Assert.Equal(result.ExpiresAt, token.ValidTo);
        }

        [Fact]
        public void GenerateToken_IncluyeClaimsDeIdentidadYRole()
        {
            var generator = new JwtTokenGenerator(
                Options.Create(BuildSettings()),
                new FixedTimeProvider(Now));

            var user = BuildUser(UserRole.User);
            var result = generator.GenerateToken(user);

            var token = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);

            Assert.Contains(token.Claims, c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == user.Id.ToString());
            Assert.Contains(token.Claims, c => c.Value == user.Email);
            Assert.Contains(token.Claims, c => c.Value == nameof(UserRole.User));
            Assert.Contains(token.Claims, c => c.Type == JwtRegisteredClaimNames.Jti && !string.IsNullOrWhiteSpace(c.Value));
        }

        [Fact]
        public void GenerateToken_SinRolLanzaInvalidOperationException()
        {
            var generator = new JwtTokenGenerator(
                Options.Create(BuildSettings()),
                new FixedTimeProvider(Now));

            Assert.Throws<InvalidOperationException>(() => generator.GenerateToken(BuildUser(role: null)));
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedTimeProvider(DateTimeOffset now) => _now = now;

            public override DateTimeOffset GetUtcNow() => _now;
        }
    }
}
