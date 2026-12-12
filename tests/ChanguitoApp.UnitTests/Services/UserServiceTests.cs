using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Services;
using ChanguitoApp.Application.Validators.User;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using FluentValidation;
using Moq;

namespace ChanguitoApp.UnitTests.Services
{
    public class UserServiceTests
    {
        private static readonly Guid CurrentUserId = Guid.NewGuid();

        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IUserRepository> _users = new();
        private readonly Mock<IRoleRepository> _roles = new();
        private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
        private readonly Mock<IPasswordHasher> _passwordHasher = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly Mock<IValidator<UpdateUserDto>> _updateValidator = new();
        private readonly UserService _sut;

        public UserServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Users).Returns(_users.Object);
            _unitOfWork.SetupGet(u => u.Roles).Returns(_roles.Object);
            _unitOfWork.SetupGet(u => u.RefreshTokens).Returns(_refreshTokens.Object);
            _refreshTokens
                .Setup(r => r.GetActiveByUserIdAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RefreshToken>());

            _sut = new UserService(
                _unitOfWork.Object,
                new CreateUserDtoValidator(),
                _updateValidator.Object,
                new UpdateUserRoleDtoValidator(),
                _passwordHasher.Object,
                _currentUser.Object,
                TimeProvider.System);
        }

        [Fact]
        public async Task GetById_DeOtroUsuarioSinSerAdmin_LanzaForbiddenException()
        {
            Authenticate(asAdmin: false);
            _users.Setup(u => u.GetByIdWithRoleAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(User(Guid.NewGuid()));

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.GetByIdAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task GetById_DeUsuarioInexistente_LanzaNotFoundException()
        {
            Authenticate(asAdmin: false);
            _users.Setup(u => u.GetByIdWithRoleAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task GetById_DelPropioUsuario_DevuelveDto()
        {
            Authenticate(asAdmin: false);
            var user = User(CurrentUserId);
            _users.Setup(u => u.GetByIdWithRoleAsync(CurrentUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var result = await _sut.GetByIdAsync(CurrentUserId);

            Assert.Equal(CurrentUserId, result.Id);
            Assert.Equal("ana@example.com", result.Email);
        }

        [Fact]
        public async Task GetAll_SinSerAdmin_LanzaForbiddenException()
        {
            Authenticate(asAdmin: false);

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.GetAllAsync());
        }

        [Fact]
        public async Task Create_SiendoAdminAsignaRolUserYNormalizaEmail()
        {
            Authenticate(asAdmin: true);
            var role = new Role { Id = Guid.NewGuid(), NameRol = UserRole.User };

            _users.Setup(u => u.EmailExistsAsync("ana@example.com", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _roles.Setup(r => r.GetByNameAsync(UserRole.User, It.IsAny<CancellationToken>()))
                .ReturnsAsync(role);
            _passwordHasher.Setup(h => h.Hash("Password1")).Returns("hash-bcrypt");
            _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .Returns((User u, CancellationToken _) => Task.FromResult(u));

            var result = await _sut.CreateAsync(new CreateUserDto
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "  ANA@Example.com ",
                Password = "Password1"
            });

            Assert.Equal("ana@example.com", result.Email);
            Assert.Equal(role.Id, result.RoleId);
            _users.Verify(u => u.AddAsync(It.Is<User>(user =>
                user.Email == "ana@example.com" &&
                user.PasswordHash == "hash-bcrypt" &&
                user.RoleId == role.Id), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_ConRoleIdInexistente_LanzaNotFoundException()
        {
            Authenticate(asAdmin: true);
            var roleId = Guid.NewGuid();

            _users.Setup(u => u.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            _roles.Setup(r => r.GetByIdAsync(roleId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Role?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(new CreateUserDto
            {
                Name = "Ana",
                LastName = "Pérez",
                Email = "ana@example.com",
                Password = "Password1",
                RoleId = roleId
            }));
        }

        [Fact]
        public async Task UpdateRole_UsuarioInexistente_LanzaNotFound()
        {
            Authenticate(asAdmin: true);
            _users.Setup(u => u.GetByIdWithRoleAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateRoleAsync(Guid.NewGuid(), new UpdateUserRoleDto { Role = UserRole.Admin }));
        }

        [Fact]
        public async Task UpdateRole_RolInexistente_LanzaNotFound()
        {
            Authenticate(asAdmin: true);
            var userRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.User };
            var user = new User { Id = Guid.NewGuid(), Name = "Ana", LastName = "Perez", Email = "ana@example.com", PasswordHash = "hash", RoleId = userRole.Id, Role = userRole };
            _users.Setup(u => u.GetByIdWithRoleAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
            _roles.Setup(r => r.GetByNameAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync((Role?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateRoleAsync(user.Id, new UpdateUserRoleDto { Role = UserRole.Admin }));
        }

        [Fact]
        public async Task UpdateRole_AdminNoPuedeQuitarseSuPropioRol_LanzaConflict()
        {
            Authenticate(asAdmin: true);
            var adminRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.Admin };
            var userRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.User };
            var adminUser = new User
            {
                Id = CurrentUserId,
                Name = "Admin",
                LastName = "Root",
                Email = "admin@example.com",
                PasswordHash = "hash",
                RoleId = adminRole.Id,
                Role = adminRole
            };

            _users.Setup(u => u.GetByIdWithRoleAsync(adminUser.Id, It.IsAny<CancellationToken>())).ReturnsAsync(adminUser);
            _roles.Setup(r => r.GetByNameAsync(UserRole.User, It.IsAny<CancellationToken>())).ReturnsAsync(userRole);

            var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateRoleAsync(adminUser.Id, new UpdateUserRoleDto { Role = UserRole.User }));
            Assert.Contains("propio rol", ex.Message);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateRole_NoSePuedeDejarSistemaSinAdmins_LanzaConflict()
        {
            Authenticate(asAdmin: true);
            var adminRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.Admin };
            var userRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.User };
            var targetAdmin = new User
            {
                Id = Guid.NewGuid(),
                Name = "Otro",
                LastName = "Admin",
                Email = "otro@example.com",
                PasswordHash = "hash",
                RoleId = adminRole.Id,
                Role = adminRole
            };

            _users.Setup(u => u.GetByIdWithRoleAsync(targetAdmin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(targetAdmin);
            _roles.Setup(r => r.GetByNameAsync(UserRole.User, It.IsAny<CancellationToken>())).ReturnsAsync(userRole);
            _roles.Setup(r => r.GetByNameAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync(adminRole);
            _users.Setup(u => u.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<User> { targetAdmin });

            var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateRoleAsync(targetAdmin.Id, new UpdateUserRoleDto { Role = UserRole.User }));
            Assert.Contains("sin administradores", ex.Message);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateRole_AdminPuedeCambiarRolDeOtroUsuario()
        {
            Authenticate(asAdmin: true);
            var adminRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.Admin };
            var userRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.User };
            var target = new User
            {
                Id = Guid.NewGuid(),
                Name = "Ana",
                LastName = "Perez",
                Email = "ana@example.com",
                PasswordHash = "hash",
                RoleId = userRole.Id,
                Role = userRole
            };

            _users.Setup(u => u.GetByIdWithRoleAsync(target.Id, It.IsAny<CancellationToken>())).ReturnsAsync(target);
            _roles.Setup(r => r.GetByNameAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync(adminRole);

            var result = await _sut.UpdateRoleAsync(target.Id, new UpdateUserRoleDto { Role = UserRole.Admin });

            Assert.Equal(adminRole.Id, result.RoleId);
            Assert.Equal("Admin", result.RoleName);
            _users.Verify(u => u.Update(target), Times.Once);
            _unitOfWork.Verify(u => u.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateRole_SinSerAdmin_LanzaForbidden()
        {
            Authenticate(asAdmin: false);

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateRoleAsync(Guid.NewGuid(), new UpdateUserRoleDto { Role = UserRole.User }));
        }
        [Fact]
        public async Task UpdateRole_AlCambiarRol_RevocaRefreshTokensActivosDelUsuario()
        {
            Authenticate(asAdmin: true);
            var adminRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.Admin };
            var userRole = new Role { Id = Guid.NewGuid(), NameRol = UserRole.User };
            var target = new User
            {
                Id = Guid.NewGuid(),
                Name = "Ana",
                LastName = "Perez",
                Email = "ana@example.com",
                PasswordHash = "hash",
                RoleId = userRole.Id,
                Role = userRole
            };
            var token1 = new RefreshToken { UserId = target.Id, TokenHash = "h1", ExpiresAtUtc = DateTime.UtcNow.AddDays(1) };
            var token2 = new RefreshToken { UserId = target.Id, TokenHash = "h2", ExpiresAtUtc = DateTime.UtcNow.AddDays(1) };

            _users.Setup(u => u.GetByIdWithRoleAsync(target.Id, It.IsAny<CancellationToken>())).ReturnsAsync(target);
            _roles.Setup(r => r.GetByNameAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync(adminRole);
            _refreshTokens.Setup(r => r.GetActiveByUserIdAsync(target.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RefreshToken> { token1, token2 });

            await _sut.UpdateRoleAsync(target.Id, new UpdateUserRoleDto { Role = UserRole.Admin });

            Assert.NotNull(token1.RevokedAtUtc);
            Assert.NotNull(token2.RevokedAtUtc);
            Assert.Equal("Revoked due to role change", token1.RevocationReason);
            Assert.Equal("Revoked due to role change", token2.RevocationReason);
            _refreshTokens.Verify(r => r.Update(token1), Times.Once);
            _refreshTokens.Verify(r => r.Update(token2), Times.Once);
            _refreshTokens.Verify(r => r.GetActiveByUserIdAsync(target.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        private void Authenticate(bool asAdmin)
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(CurrentUserId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(asAdmin);
        }

        private static User User(Guid id) => new()
        {
            Id = id,
            Name = "Ana",
            LastName = "Pérez",
            Email = "ana@example.com",
            PasswordHash = "hash-bcrypt",
            RoleId = Guid.NewGuid(),
            Role = new Role { NameRol = UserRole.User }
        };
    }
}
