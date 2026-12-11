using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.Auth;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using Moq;

namespace ChanguitoApp.UnitTests.Services
{
    public class AuthServiceTests
    {
        private static readonly JwtTokenResult Token =
            new("token-jwt", new DateTime(2026, 1, 1, 12, 30, 0, DateTimeKind.Utc));

        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IUserRepository> _users = new();
        private readonly Mock<IRoleRepository> _roles = new();
        private readonly Mock<IPasswordHasher> _passwordHasher = new();
        private readonly Mock<IJwtTokenGenerator> _jwtTokenGenerator = new();
        private readonly AuthService _sut;

        public AuthServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Users).Returns(_users.Object);
            _unitOfWork.SetupGet(u => u.Roles).Returns(_roles.Object);

            _sut = new AuthService(
                _unitOfWork.Object,
                new RegisterDtoValidator(),
                new LoginDtoValidator(),
                _passwordHasher.Object,
                _jwtTokenGenerator.Object);
        }

        [Fact]
        public async Task Register_ConDatosValidos_CreaUsuarioConRolUserYEmailNormalizado()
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
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
            _roles.Verify(r => r.GetByNameAsync(UserRole.User, It.IsAny<CancellationToken>()), Times.Once);

            Assert.Equal("token-jwt", response.AccessToken);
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
        public async Task Login_ConCredencialesValidas_DevuelveToken()
        {
            var role = Role(UserRole.User);
            var user = User("ana@example.com", role);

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
            Assert.Equal("ana@example.com", response.User.Email);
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
        public async Task Login_ConContrasenaIncorrecta_LanzaUnauthorizedException()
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
    }
}
