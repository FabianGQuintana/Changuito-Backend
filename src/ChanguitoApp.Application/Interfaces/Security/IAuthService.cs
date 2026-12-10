using ChanguitoApp.Application.DTOs.Auth;

namespace ChanguitoApp.Application.Interfaces.Security
{
    /// <summary>
    /// Casos de uso de autenticación: registro y login.
    /// </summary>
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default);
        Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default);
    }
}
