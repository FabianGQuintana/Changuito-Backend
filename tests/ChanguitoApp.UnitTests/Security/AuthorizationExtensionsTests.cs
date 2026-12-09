using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Domain.Enums;
using Moq;

namespace ChanguitoApp.UnitTests.Security
{
    public class AuthorizationExtensionsTests
    {
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private static readonly Guid CurrentUserId = Guid.NewGuid();

        [Fact]
        public void EnsureAuthenticated_SinSesion_LanzaUnauthorizedException()
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(false);

            Assert.Throws<UnauthorizedException>(() => _currentUser.Object.EnsureAuthenticated());
        }

        [Fact]
        public void EnsureAdmin_SinRolAdmin_LanzaForbiddenException()
        {
            Authenticate(asAdmin: false);

            Assert.Throws<ForbiddenException>(() => _currentUser.Object.EnsureAdmin());
        }

        [Fact]
        public void EnsureAdmin_ConRolAdmin_DevuelveUserId()
        {
            Authenticate(asAdmin: true);

            Assert.Equal(CurrentUserId, _currentUser.Object.EnsureAdmin());
        }

        [Fact]
        public void EnsureOwnerOrAdmin_ConOtroDuenoYComun_LanzaForbiddenException()
        {
            Authenticate(asAdmin: false);

            Assert.Throws<ForbiddenException>(() => _currentUser.Object.EnsureOwnerOrAdmin(Guid.NewGuid()));
        }

        [Fact]
        public void EnsureOwnerOrAdmin_ConMismoUsuario_DevuelveUserId()
        {
            Authenticate(asAdmin: false);

            Assert.Equal(CurrentUserId, _currentUser.Object.EnsureOwnerOrAdmin(CurrentUserId));
        }

        [Fact]
        public void EnsureOwnerOrAdmin_AdminSobreOtroRecurso_DevuelveUserId()
        {
            Authenticate(asAdmin: true);

            Assert.Equal(CurrentUserId, _currentUser.Object.EnsureOwnerOrAdmin(Guid.NewGuid()));
        }

        private void Authenticate(bool asAdmin)
        {
            _currentUser.SetupGet(c => c.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(c => c.UserId).Returns(CurrentUserId);
            _currentUser.Setup(c => c.IsInRole(nameof(UserRole.Admin))).Returns(asAdmin);
        }
    }
}
