using ChanguitoApp.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.UnitTests.Security
{
    public class BcryptPasswordHasherTests
    {
        private readonly BcryptPasswordHasher _sut =
            new(Options.Create(new PasswordHasherSettings { WorkFactor = 4 }));

        [Fact]
        public void Hash_GeneraHashDistintoDeLaContrasena()
        {
            var hash = _sut.Hash("Password1");

            Assert.False(string.IsNullOrWhiteSpace(hash));
            Assert.NotEqual("Password1", hash);
        }

        [Fact]
        public void Hash_ConWorkFactorGeneraHashesDistintos()
        {
            var first = _sut.Hash("Password1");
            var second = _sut.Hash("Password1");

            Assert.NotEqual(first, second);
        }

        [Fact]
        public void Verify_ConContrasenaCorrectaDevuelveTrue()
        {
            var hash = _sut.Hash("Password1");

            Assert.True(_sut.Verify("Password1", hash));
        }

        [Fact]
        public void Verify_ConContrasenaIncorrectaDevuelveFalse()
        {
            var hash = _sut.Hash("Password1");

            Assert.False(_sut.Verify("OtraPassword1", hash));
        }

        [Fact]
        public void Verify_ConHashInvalidoDevuelveFalse()
        {
            Assert.False(_sut.Verify("Password1", "esto-no-es-un-hash-bcrypt"));
        }

        [Fact]
        public void Verify_ConValoresVaciosDevuelveFalse()
        {
            Assert.False(_sut.Verify("", "hash"));
            Assert.False(_sut.Verify("Password1", ""));
        }

        [Fact]
        public void Hash_ConContrasenaVaciaLanzaArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _sut.Hash("   "));
        }
    }
}
