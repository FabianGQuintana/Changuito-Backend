using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ChanguitoApp.Infrastructure.Security;
using Microsoft.AspNetCore.Http;

namespace ChanguitoApp.UnitTests.Security
{
    public class CurrentUserServiceTests
    {
        [Fact]
        public void SinHttpContext_DevuelveUsuarioAnonimo()
        {
            var sut = new CurrentUserService(new HttpContextAccessor());

            Assert.False(sut.IsAuthenticated);
            Assert.Null(sut.UserId);
            Assert.Null(sut.Email);
            Assert.Null(sut.Role);
        }

        [Fact]
        public void ConClaims_LeeUsuarioEmailYRole()
        {
            var userId = Guid.NewGuid();
            var sut = CreateService(new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, "ana@example.com"),
                new Claim(ClaimTypes.Role, "Admin")
            }, authenticationType: "Test")));

            Assert.True(sut.IsAuthenticated);
            Assert.Equal(userId, sut.UserId);
            Assert.Equal("ana@example.com", sut.Email);
            Assert.Equal("Admin", sut.Role);
            Assert.True(sut.IsInRole("Admin"));
            Assert.False(sut.IsInRole("User"));
        }

        [Fact]
        public void ConSubInvalido_UserIdEsNull()
        {
            var sut = CreateService(new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, "no-es-un-guid")
            }, authenticationType: "Test")));

            Assert.Null(sut.UserId);
        }

        [Fact]
        public void ConNameIdentifier_ResuelveUserIdComoRespaldo()
        {
            var userId = Guid.NewGuid();
            var sut = CreateService(new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString())
            }, authenticationType: "Test")));

            Assert.Equal(userId, sut.UserId);
        }

        private static CurrentUserService CreateService(ClaimsPrincipal principal)
        {
            var context = new DefaultHttpContext { User = principal };
            return new CurrentUserService(new HttpContextAccessor { HttpContext = context });
        }
    }
}
