using ChanguitoApp.Application.DTOs.Auth;

namespace ChanguitoApp.Application.Interfaces.Security
{
    /// <summary>
    /// Casos de uso de autenticación: registro, login, rotación de refresh token y revocación.
    /// </summary>
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default);
        Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default);
        Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto dto, CancellationToken ct = default);
        Task RevokeAsync(RevokeTokenRequestDto dto, CancellationToken ct = default);
    }
}
