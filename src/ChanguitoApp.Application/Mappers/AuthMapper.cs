using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Mappers
{
    /// <summary>
    /// Conversiones manuales para el flujo de autenticación.
    /// </summary>
    public static class AuthMapper
    {
        /// <summary>
        /// Crea la entidad de usuario a partir del DTO de registro.
        /// El hash lo calcula el servicio; la contraseña en texto plano nunca se copia.
        /// El rol lo asigna AuthService.
        /// </summary>
        public static User ToEntity(this RegisterDto dto, string passwordHash)
        {
            ArgumentNullException.ThrowIfNull(dto);
            ArgumentNullException.ThrowIfNull(passwordHash);

            return new User
            {
                Name = dto.Name,
                LastName = dto.LastName,
                Email = dto.Email,
                PasswordHash = passwordHash
            };
        }

        /// <summary>
        /// Construye la respuesta de autenticación con el access token, refresh token y datos básicos del usuario.
        /// </summary>
        public static AuthResponseDto ToAuthResponse(
            this User entity,
            JwtTokenResult token,
            RefreshTokenResult refreshToken)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(token);
            ArgumentNullException.ThrowIfNull(refreshToken);

            return new AuthResponseDto
            {
                AccessToken = token.AccessToken,
                ExpiresAt = token.ExpiresAt,
                RefreshToken = refreshToken.RawToken,
                RefreshTokenExpiresAt = refreshToken.ExpiresAtUtc,
                TokenType = "Bearer",
                User = entity.ToDto()
            };
        }
    }
}
