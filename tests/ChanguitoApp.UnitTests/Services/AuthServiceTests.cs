using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Options;
using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Auth;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using Microsoft.Extensions.Options;
using Moq;

namespace ChanguitoApp.UnitTests.Services
{
    public class AuthServiceTests
    {
        private static readonly DateTimeOffset Now =
            new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        private static readonly JwtTokenResult Token =
            new("token-jwt", new DateTime(2026, 1, 1, 12, 15, 0, DateTimeKind.Utc));

        private static readonly RefreshTokenResult RefreshTokenValue =
            new("raw-refresh-token", "hashed-refresh-token", new DateTime(2026, 1, 8, 12, 0, 0, DateTimeKind.Utc));

        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IUserRepository> _users = new();
        private readonly Mock<IRoleRepository> _roles = new();
        private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
        private readonly Mock<IPasswordHasher> _passwordHasher = new();
        private readonly Mock<IJwtTokenGenerator> _jwtTokenGenerator = new();
        private readonly Mock<IRefreshTokenGenerator> _refreshTokenGenerator = new();
        private readonly AuthSecurityOptions _securityOptions = new()
        {
            RefreshTokenDays = 7,
            MaxFailedLoginAttempts = 3,
            LockoutMinutes = 15
        };
        private readonly FixedTimeProvider _timeProvider = new(Now);
        private readonly AuthService _sut;

        public AuthServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Users).Returns(_users.Object);
            _unitOfWork.SetupGet(u => u.Roles).Returns(_roles.Object);
            _unitOfWork.SetupGet(u => u.RefreshTokens).Returns(_refreshTokens.Object);

            _refreshTokens
                .Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
                .Returns((RefreshToken rt, CancellationToken _) => Task.FromResult(rt));

            _refreshTokenGenerator
                .Setup(g => g.GenerateToken())
                .Returns(RefreshTokenValue);

            _sut = new AuthService(
                _unitOfWork.Object,
                new RegisterDtoValidator(),
                new LoginDtoValidator(),
                new RefreshTokenRequestDtoValidator(),
                new RevokeTokenRequestDtoValidator(),
                _passwordHasher.Object,
                _jwtTokenGenerator.Object,
                _refreshTokenGenerator.Object,
                Options.Create(_securityOptions),
                _timeProvider);
        }

        [Fact]
        public async Task Register_ConDatosValidos_CreaUsuarioConRolUserYRefreshTokenHasheado()
        {
            var role = Role(UserRole.User);
            var dto = new RegisterDto
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "  ANA@Example.COM ",
                Password = "Password1"
            };

            _users.Setup(u => u.EmailExistsAsync("ana@example.com", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _roles.Setup(r => r.GetByNameAsync(UserRole.User, It.IsAny<CancellationToken>()))
                .ReturnsAsync(role);
            _passwordHasher.Setup(h => h.Hash(dto.Password)).Returns("hash-bcrypt");
            _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .Returns((User u, CancellationToken _) => Task.FromResult(u));
            _jwtTokenGenerator.Setup(j => j.GenerateToken(It.IsAny<User>())).Returns(Token);

            var response = await _sut.RegisterAsync(dto);

            _users.Verify(u => u.AddAsync(It.Is<User>(user =>
                user.Email == "ana@example.com" &&
                user.PasswordHash == "hash-bcrypt" &&
                user.RoleId == role.Id &&
                user.Role == role), It.IsAny<CancellationToken>()), Times.Once);

            _refreshTokens.Verify(r => r.AddAsync(It.Is<RefreshToken>(rt =>
                rt.TokenHash == RefreshTokenValue.TokenHash &&
                rt.ExpiresAtUtc == RefreshTokenValue.ExpiresAtUtc), It.IsAny<CancellationToken>()), Times.Once);

            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal("token-jwt", response.AccessToken);
            Assert.Equal(RefreshTokenValue.RawToken, response.RefreshToken);
            Assert.Equal(RefreshTokenValue.ExpiresAtUtc, response.RefreshTokenExpiresAt);
            Assert.Equal("ana@example.com", response.User.Email);
            Assert.Equal(Token.ExpiresAt, response.ExpiresAt);
        }

        [Fact]
        public async Task Register_ConEmailDuplicado_LanzaConflictException()
        {
            _users.Setup(u => u.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(ValidRegisterDto()));
        }

        [Fact]
        public async Task Register_SinRolUserConfigurado_LanzaConflictException()
        {
            _users.Setup(u => u.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _roles.Setup(r => r.GetByNameAsync(UserRole.User, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Role?)null);

            await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(ValidRegisterDto()));
        }

        [Fact]
        public async Task Register_ConDatosInvalidos_LanzaValidationException()
        {
            var dto = new RegisterDto
            {
                Name = "",
                LastName = "",
                Email = "no-es-email",
                Password = "corta"
            };

            await Assert.ThrowsAsync<ChanguitoApp.Application.Common.Exceptions.ValidationException>(
                () => _sut.RegisterAsync(dto));
        }

        [Fact]
        public async Task Login_ConCredencialesValidas_DevuelveTokensYReiniciaIntentosFallidos()
        {
            var role = Role(UserRole.User);
            var user = User("ana@example.com", role);
            user.FailedLoginAttempts = 2;

            _users.Setup(u => u.GetByEmailAsync("ana@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasher.Setup(h => h.Verify("Password1", user.PasswordHash)).Returns(true);
            _jwtTokenGenerator.Setup(j => j.GenerateToken(user)).Returns(Token);

            var response = await _sut.LoginAsync(new LoginDto
            {
                Email = "  ANA@example.com ",
                Password = "Password1"
            });

            Assert.Equal("token-jwt", response.AccessToken);
            Assert.Equal(RefreshTokenValue.RawToken, response.RefreshToken);
            Assert.Equal("ana@example.com", response.User.Email);
            Assert.Equal(0, user.FailedLoginAttempts);
            Assert.Null(user.LockoutEndUtc);
            _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Login_ConEmailInexistente_LanzaUnauthorizedException()
        {
            _users.Setup(u => u.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.LoginAsync(new LoginDto
            {
                Email = "ana@example.com",
                Password = "Password1"
            }));
        }

        [Fact]
        public async Task Login_ConContrasenaIncorrecta_IncrementaIntentosYLanzaUnauthorizedException()
        {
            var user = User("ana@example.com", Role(UserRole.User));

            _users.Setup(u => u.GetByEmailAsync("ana@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasher.Setup(h => h.Verify("Incorrecta1", user.PasswordHash)).Returns(false);

            await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.LoginAsync(new LoginDto
            {
                Email = "ana@example.com",
                Password = "Incorrecta1"
            }));

            Assert.Equal(1, user.FailedLoginAttempts);
            Assert.Null(user.LockoutEndUtc);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Login_AlAlcanzarMaximoDeIntentosFallidos_BloqueaCuentaYLanzaAccountLockedException()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            user.FailedLoginAttempts = 2; // MaxFailedLoginAttempts = 3

            _users.Setup(u => u.GetByEmailAsync("ana@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasher.Setup(h => h.Verify("Incorrecta1", user.PasswordHash)).Returns(false);

            var ex = await Assert.ThrowsAsync<AccountLockedException>(() => _sut.LoginAsync(new LoginDto
            {
                Email = "ana@example.com",
                Password = "Incorrecta1"
            }));

            Assert.Equal(3, user.FailedLoginAttempts);
            Assert.Equal(Now.UtcDateTime.AddMinutes(15), user.LockoutEndUtc);
            Assert.Equal(user.LockoutEndUtc, ex.LockoutEndUtc);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Login_CuandoCuentaEstaBloqueada_RechazaSinVerificarContrasena()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            user.FailedLoginAttempts = 3;
            user.LockoutEndUtc = Now.UtcDateTime.AddMinutes(10);

            _users.Setup(u => u.GetByEmailAsync("ana@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            await Assert.ThrowsAsync<AccountLockedException>(() => _sut.LoginAsync(new LoginDto
            {
                Email = "ana@example.com",
                Password = "Password1"
            }));

            _passwordHasher.Verify(h => h.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Login_CuandoBloqueoExpiro_PermiteIniciarSesionYReseteaContador()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            user.FailedLoginAttempts = 3;
            user.LockoutEndUtc = Now.UtcDateTime.AddMinutes(-1);

            _users.Setup(u => u.GetByEmailAsync("ana@example.com", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);
            _passwordHasher.Setup(h => h.Verify("Password1", user.PasswordHash)).Returns(true);
            _jwtTokenGenerator.Setup(j => j.GenerateToken(user)).Returns(Token);

            var response = await _sut.LoginAsync(new LoginDto
            {
                Email = "ana@example.com",
                Password = "Password1"
            });

            Assert.Equal("token-jwt", response.AccessToken);
            Assert.Equal(0, user.FailedLoginAttempts);
            Assert.Null(user.LockoutEndUtc);
        }

        [Fact]
        public async Task Refresh_ConTokenActivo_RotaTokenYDevuelveNuevosTokens()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            var stored = new RefreshToken
            {
                TokenHash = "old-hash",
                UserId = user.Id,
                User = user,
                ExpiresAtUtc = Now.UtcDateTime.AddDays(3)
            };

            _refreshTokenGenerator.Setup(g => g.HashToken("old-raw")).Returns("old-hash");
            _refreshTokens.Setup(r => r.GetByTokenHashWithUserAsync("old-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(stored);
            _jwtTokenGenerator.Setup(j => j.GenerateToken(user)).Returns(Token);

            var response = await _sut.RefreshAsync(new RefreshTokenRequestDto { RefreshToken = "old-raw" });

            Assert.True(stored.IsRevoked);
            Assert.Equal(RefreshTokenValue.TokenHash, stored.ReplacedByTokenHash);
            Assert.Equal(RefreshTokenValue.RawToken, response.RefreshToken);
            Assert.Equal(Token.AccessToken, response.AccessToken);
            _refreshTokens.Verify(r => r.AddAsync(It.Is<RefreshToken>(rt =>
                rt.TokenHash == RefreshTokenValue.TokenHash &&
                rt.UserId == user.Id), It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Refresh_ConTokenYaRevocado_RevocaTodosLosTokensActivosDelUsuarioYLanzaUnauthorized()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            var reused = new RefreshToken
            {
                TokenHash = "reused-hash",
                UserId = user.Id,
                User = user,
                ExpiresAtUtc = Now.UtcDateTime.AddDays(3),
                RevokedAtUtc = Now.UtcDateTime.AddMinutes(-5)
            };
            var activeSession = new RefreshToken
            {
                TokenHash = "other-active-hash",
                UserId = user.Id,
                User = user,
                ExpiresAtUtc = Now.UtcDateTime.AddDays(6)
            };

            _refreshTokenGenerator.Setup(g => g.HashToken("reused-raw")).Returns("reused-hash");
            _refreshTokens.Setup(r => r.GetByTokenHashWithUserAsync("reused-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(reused);
            _refreshTokens.Setup(r => r.GetActiveByUserIdAsync(user.Id, Now.UtcDateTime, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RefreshToken> { activeSession });

            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                _sut.RefreshAsync(new RefreshTokenRequestDto { RefreshToken = "reused-raw" }));

            Assert.True(activeSession.IsRevoked);
            _refreshTokens.Verify(r => r.Update(activeSession), Times.Once);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Refresh_ConTokenExpirado_LanzaUnauthorizedException()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            var expired = new RefreshToken
            {
                TokenHash = "expired-hash",
                UserId = user.Id,
                User = user,
                ExpiresAtUtc = Now.UtcDateTime.AddMinutes(-1)
            };

            _refreshTokenGenerator.Setup(g => g.HashToken("expired-raw")).Returns("expired-hash");
            _refreshTokens.Setup(r => r.GetByTokenHashWithUserAsync("expired-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(expired);

            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                _sut.RefreshAsync(new RefreshTokenRequestDto { RefreshToken = "expired-raw" }));
        }

        [Fact]
        public async Task Revoke_ConTokenActivo_MarcaComoRevocadoYGuarda()
        {
            var user = User("ana@example.com", Role(UserRole.User));
            var stored = new RefreshToken
            {
                TokenHash = "active-hash",
                UserId = user.Id,
                User = user,
                ExpiresAtUtc = Now.UtcDateTime.AddDays(3)
            };

            _refreshTokenGenerator.Setup(g => g.HashToken("active-raw")).Returns("active-hash");
            _refreshTokens.Setup(r => r.GetByTokenHashWithUserAsync("active-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(stored);

            await _sut.RevokeAsync(new RevokeTokenRequestDto { RefreshToken = "active-raw" });

            Assert.True(stored.IsRevoked);
            Assert.Equal(Now.UtcDateTime, stored.RevokedAtUtc);
            _refreshTokens.Verify(r => r.Update(stored), Times.Once);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Revoke_ConTokenInexistente_EsIdempotenteYNoFalla()
        {
            _refreshTokenGenerator.Setup(g => g.HashToken("missing-raw")).Returns("missing-hash");
            _refreshTokens.Setup(r => r.GetByTokenHashWithUserAsync("missing-hash", It.IsAny<CancellationToken>()))
                .ReturnsAsync((RefreshToken?)null);

            await _sut.RevokeAsync(new RevokeTokenRequestDto { RefreshToken = "missing-raw" });

            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        private static RegisterDto ValidRegisterDto() => new()
        {
            Name = "Ana",
            LastName = "Pérez",
            Email = "ana@example.com",
            Password = "Password1"
        };

        private static Role Role(UserRole name) => new()
        {
            Id = name == UserRole.Admin
                ? Guid.Parse("11111111-1111-1111-1111-111111111111")
                : Guid.Parse("22222222-2222-2222-2222-222222222222"),
            NameRol = name
        };

        private static User User(string email, Role role) => new()
        {
            Name = "Ana",
            LastName = "Pérez",
            Email = email,
            PasswordHash = "hash-bcrypt",
            RoleId = role.Id,
            Role = role
        };

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedTimeProvider(DateTimeOffset now) => _now = now;

            public override DateTimeOffset GetUtcNow() => _now;
        }
    }
}
