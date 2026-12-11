using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.Common.Options;
using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Registro, login con bloqueo temporal tras intentos fallidos, y manejo de refresh tokens
    /// con rotación, detección de reutilización y revocación.
    /// Nunca loguea ni devuelve contraseñas ni hashes.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<RegisterDto> _registerValidator;
        private readonly IValidator<LoginDto> _loginValidator;
        private readonly IValidator<RefreshTokenRequestDto> _refreshValidator;
        private readonly IValidator<RevokeTokenRequestDto> _revokeValidator;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;
        private readonly IRefreshTokenGenerator _refreshTokenGenerator;
        private readonly AuthSecurityOptions _securityOptions;
        private readonly TimeProvider _timeProvider;

        public AuthService(
            IUnitOfWork unitOfWork,
            IValidator<RegisterDto> registerValidator,
            IValidator<LoginDto> loginValidator,
            IValidator<RefreshTokenRequestDto> refreshValidator,
            IValidator<RevokeTokenRequestDto> revokeValidator,
            IPasswordHasher passwordHasher,
            IJwtTokenGenerator jwtTokenGenerator,
            IRefreshTokenGenerator refreshTokenGenerator,
            IOptions<AuthSecurityOptions> securityOptions,
            TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
            _refreshValidator = refreshValidator;
            _revokeValidator = revokeValidator;
            _passwordHasher = passwordHasher;
            _jwtTokenGenerator = jwtTokenGenerator;
            _refreshTokenGenerator = refreshTokenGenerator;
            _securityOptions = securityOptions.Value;
            _timeProvider = timeProvider;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
        {
            await _registerValidator.ValidateRequestAsync(dto, ct);

            var email = NormalizeEmail(dto.Email);

            if (await _unitOfWork.Users.EmailExistsAsync(email, null, ct))
            {
                throw new ConflictException("El correo electrónico ya está registrado.");
            }

            // El registro público siempre asigna el rol User: nunca permite auto-asignarse Admin.
            var role = await _unitOfWork.Roles.GetByNameAsync(UserRole.User, ct)
                ?? throw new ConflictException("El rol por defecto 'User' no está configurado.");

            var passwordHash = _passwordHasher.Hash(dto.Password);
            var user = dto.ToEntity(passwordHash);
            user.Email = email;
            user.RoleId = role.Id;
            user.Role = role;

            var accessToken = _jwtTokenGenerator.GenerateToken(user);
            var refreshToken = _refreshTokenGenerator.GenerateToken();

            await _unitOfWork.Users.AddAsync(user, ct);
            await _unitOfWork.RefreshTokens.AddAsync(BuildRefreshTokenEntity(user.Id, refreshToken), ct);
            await _unitOfWork.SaveAsync(ct);

            return user.ToAuthResponse(accessToken, refreshToken);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default)
        {
            await _loginValidator.ValidateRequestAsync(dto, ct);

            var email = NormalizeEmail(dto.Email);
            var user = await _unitOfWork.Users.GetByEmailAsync(email, ct);

            // Mensaje genérico: no revela si el email existe.
            if (user is null)
            {
                throw new UnauthorizedException("Credenciales inválidas.");
            }

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            if (user.IsLockedOut(utcNow))
            {
                throw new AccountLockedException(
                    "La cuenta está temporalmente bloqueada por múltiples intentos fallidos. Intente nuevamente más tarde.",
                    user.LockoutEndUtc);
            }

            if (!_passwordHasher.Verify(dto.Password, user.PasswordHash))
            {
                user.RecordFailedLogin(
                    _securityOptions.MaxFailedLoginAttempts,
                    TimeSpan.FromMinutes(_securityOptions.LockoutMinutes),
                    utcNow);

                _unitOfWork.Users.Update(user);
                await _unitOfWork.SaveAsync(ct);

                if (user.IsLockedOut(utcNow))
                {
                    throw new AccountLockedException(
                        "La cuenta ha sido bloqueada temporalmente por múltiples intentos fallidos. Intente nuevamente más tarde.",
                        user.LockoutEndUtc);
                }

                throw new UnauthorizedException("Credenciales inválidas.");
            }

            if (user.FailedLoginAttempts > 0 || user.LockoutEndUtc.HasValue)
            {
                user.ResetFailedLoginAttempts();
                _unitOfWork.Users.Update(user);
            }

            var accessToken = _jwtTokenGenerator.GenerateToken(user);
            var refreshToken = _refreshTokenGenerator.GenerateToken();

            await _unitOfWork.RefreshTokens.AddAsync(BuildRefreshTokenEntity(user.Id, refreshToken), ct);
            await _unitOfWork.SaveAsync(ct);

            return user.ToAuthResponse(accessToken, refreshToken);
        }

        public async Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto dto, CancellationToken ct = default)
        {
            await _refreshValidator.ValidateRequestAsync(dto, ct);

            var tokenHash = _refreshTokenGenerator.HashToken(dto.RefreshToken);
            var stored = await _unitOfWork.RefreshTokens.GetByTokenHashWithUserAsync(tokenHash, ct);

            if (stored is null)
            {
                throw new UnauthorizedException("Refresh token inválido.");
            }

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;

            // Detección de reutilización: si el token ya estaba revocado/rotado, revocamos toda sesión activa del usuario.
            if (stored.IsRevoked)
            {
                var activeTokens = await _unitOfWork.RefreshTokens.GetActiveByUserIdAsync(stored.UserId, utcNow, ct);
                foreach (var active in activeTokens)
                {
                    active.Revoke(utcNow, "Revoked due to refresh token reuse detection");
                    _unitOfWork.RefreshTokens.Update(active);
                }

                if (activeTokens.Count > 0)
                {
                    await _unitOfWork.SaveAsync(ct);
                }

                throw new UnauthorizedException("Refresh token revocado o reutilizado. Inicie sesión nuevamente.");
            }

            if (stored.IsExpired(utcNow))
            {
                throw new UnauthorizedException("Refresh token expirado.");
            }

            if (stored.User.IsLockedOut(utcNow))
            {
                throw new AccountLockedException(
                    "La cuenta está temporalmente bloqueada. Intente nuevamente más tarde.",
                    stored.User.LockoutEndUtc);
            }

            var accessToken = _jwtTokenGenerator.GenerateToken(stored.User);
            var newRefreshToken = _refreshTokenGenerator.GenerateToken();

            stored.Revoke(utcNow, "Rotated", newRefreshToken.TokenHash);
            _unitOfWork.RefreshTokens.Update(stored);
            await _unitOfWork.RefreshTokens.AddAsync(BuildRefreshTokenEntity(stored.UserId, newRefreshToken), ct);
            await _unitOfWork.SaveAsync(ct);

            return stored.User.ToAuthResponse(accessToken, newRefreshToken);
        }

        public async Task RevokeAsync(RevokeTokenRequestDto dto, CancellationToken ct = default)
        {
            await _revokeValidator.ValidateRequestAsync(dto, ct);

            var tokenHash = _refreshTokenGenerator.HashToken(dto.RefreshToken);
            var stored = await _unitOfWork.RefreshTokens.GetByTokenHashWithUserAsync(tokenHash, ct);

            // Idempotente: no revela si el token existía o ya estaba revocado.
            if (stored is null || stored.IsRevoked)
            {
                return;
            }

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            stored.Revoke(utcNow, "Revoked by user");
            _unitOfWork.RefreshTokens.Update(stored);
            await _unitOfWork.SaveAsync(ct);
        }

        private static RefreshToken BuildRefreshTokenEntity(Guid userId, RefreshTokenResult token) => new()
        {
            UserId = userId,
            TokenHash = token.TokenHash,
            ExpiresAtUtc = token.ExpiresAtUtc
        };

        private static string NormalizeEmail(string email)
            => email.Trim().ToLowerInvariant();
    }
}
