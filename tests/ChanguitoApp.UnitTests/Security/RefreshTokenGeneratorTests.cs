using ChanguitoApp.Application.Common.Options;
using ChanguitoApp.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.UnitTests.Security
{
    public class RefreshTokenGeneratorTests
    {
        private static readonly DateTimeOffset Now =
            new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void GenerateToken_DevuelveTokenSeguroHashDistintoYExpiracionConfigurada()
        {
            var generator = new RefreshTokenGenerator(
                Options.Create(new AuthSecurityOptions { RefreshTokenDays = 7 }),
                new FixedTimeProvider(Now));

            var result = generator.GenerateToken();

            Assert.False(string.IsNullOrWhiteSpace(result.RawToken));
            Assert.Equal(64, result.TokenHash.Length);
            Assert.NotEqual(result.RawToken, result.TokenHash);
            Assert.Equal(result.TokenHash, generator.HashToken(result.RawToken));
            Assert.Equal(Now.UtcDateTime.AddDays(7), result.ExpiresAtUtc);
        }

        [Fact]
        public void GenerateToken_EnDosLlamadasProduceValoresUnicos()
        {
            var generator = new RefreshTokenGenerator(
                Options.Create(new AuthSecurityOptions { RefreshTokenDays = 7 }),
                new FixedTimeProvider(Now));

            var first = generator.GenerateToken();
            var second = generator.GenerateToken();

            Assert.NotEqual(first.RawToken, second.RawToken);
            Assert.NotEqual(first.TokenHash, second.TokenHash);
        }

        [Fact]
        public void HashToken_ConEntradaVaciaLanzaArgumentException()
        {
            var generator = new RefreshTokenGenerator(
                Options.Create(new AuthSecurityOptions()),
                new FixedTimeProvider(Now));

            Assert.Throws<ArgumentException>(() => generator.HashToken("   "));
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedTimeProvider(DateTimeOffset now) => _now = now;

            public override DateTimeOffset GetUtcNow() => _now;
        }
    }
}
