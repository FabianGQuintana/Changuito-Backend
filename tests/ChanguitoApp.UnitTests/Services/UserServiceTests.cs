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
        private readonly Mock<IPasswordHasher> _passwordHasher = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly Mock<IValidator<UpdateUserDto>> _updateValidator = new();
        private readonly UserService _sut;

        public UserServiceTests()
        {
            _unitOfWork.SetupGet(u => u.Users).Returns(_users.Object);
            _unitOfWork.SetupGet(u => u.Roles).Returns(_roles.Object);

            _sut = new UserService(
                _unitOfWork.Object,
                new CreateUserDtoValidator(),
                _updateValidator.Object,
                _passwordHasher.Object,
                _currentUser.Object);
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
