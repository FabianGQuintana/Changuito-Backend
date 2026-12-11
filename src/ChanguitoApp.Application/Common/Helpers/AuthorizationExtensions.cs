using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Domain.Enums;

namespace ChanguitoApp.Application.Common.Helpers
{
    /// <summary>
    /// Reglas de autorización reutilizables por los servicios.
    /// Usa siempre el usuario autenticado del token.
    /// </summary>
    public static class AuthorizationExtensions
    {
        public static Guid EnsureAuthenticated(this ICurrentUserService currentUser)
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null)
            {
                throw new UnauthorizedException("Se requiere autenticación para realizar esta operación.");
            }

            return currentUser.UserId.Value;
        }

        public static Guid EnsureAdmin(this ICurrentUserService currentUser)
        {
            var userId = currentUser.EnsureAuthenticated();

            if (!currentUser.IsInRole(nameof(UserRole.Admin)))
            {
                throw new ForbiddenException("La operación requiere el rol Admin.");
            }

            return userId;
        }

        public static Guid EnsureOwnerOrAdmin(this ICurrentUserService currentUser, Guid ownerId)
        {
            var userId = currentUser.EnsureAuthenticated();

            if (userId != ownerId && !currentUser.IsInRole(nameof(UserRole.Admin)))
            {
                throw new ForbiddenException("No tiene permiso para acceder a este recurso.");
            }

            return userId;
        }

        public static bool IsAdmin(this ICurrentUserService currentUser)
            => currentUser.IsInRole(nameof(UserRole.Admin));
    }
}
