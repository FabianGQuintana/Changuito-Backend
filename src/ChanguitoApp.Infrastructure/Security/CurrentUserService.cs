using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ChanguitoApp.Application.Interfaces.Security;
using Microsoft.AspNetCore.Http;

namespace ChanguitoApp.Infrastructure.Security
{
    /// <summary>
    /// Lee el usuario autenticado desde los claims del token en la petición HTTP.
    /// </summary>
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

        public Guid? UserId
        {
            get
            {
                var value = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                return Guid.TryParse(value, out var id) ? id : null;
            }
        }

        public string? Email
            => Principal?.FindFirstValue(JwtRegisteredClaimNames.Email)
               ?? Principal?.FindFirstValue(ClaimTypes.Email);

        public string? Role
            => Principal?.FindFirstValue(ClaimTypes.Role);

        public bool IsInRole(string role)
            => Principal?.IsInRole(role) ?? false;
    }
}
