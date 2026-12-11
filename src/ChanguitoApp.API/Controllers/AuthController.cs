using ChanguitoApp.API.Security;
using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.Interfaces.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ChanguitoApp.API.Controllers
{
    /// <summary>
    /// Registro, inicio de sesión, rotación de refresh tokens y revocación.
    /// Devuelve access tokens JWT y refresh tokens opacos; nunca expone contraseñas ni hashes.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Registra un usuario nuevo con el rol User y devuelve su access token y refresh token.</summary>
        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitingPolicies.Auth)]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<AuthResponseDto>> Register(
            [FromBody] RegisterDto dto,
            CancellationToken ct = default)
        {
            var response = await _authService.RegisterAsync(dto, ct);
            return StatusCode(StatusCodes.Status201Created, response);
        }

        /// <summary>Inicia sesión y devuelve un access token JWT junto con un refresh token.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitingPolicies.Auth)]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<AuthResponseDto>> Login(
            [FromBody] LoginDto dto,
            CancellationToken ct = default)
        {
            var response = await _authService.LoginAsync(dto, ct);
            return Ok(response);
        }

        /// <summary>Rota un refresh token vigente y devuelve un nuevo par de access token y refresh token.</summary>
        [HttpPost("refresh")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitingPolicies.Auth)]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<AuthResponseDto>> Refresh(
            [FromBody] RefreshTokenRequestDto dto,
            CancellationToken ct = default)
        {
            var response = await _authService.RefreshAsync(dto, ct);
            return Ok(response);
        }

        /// <summary>Revoca un refresh token (cierre de sesión).</summary>
        [HttpPost("revoke")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitingPolicies.Auth)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Revoke(
            [FromBody] RevokeTokenRequestDto dto,
            CancellationToken ct = default)
        {
            await _authService.RevokeAsync(dto, ct);
            return NoContent();
        }
    }
}
