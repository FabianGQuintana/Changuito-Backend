using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Auth;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Enums;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Registro y login. Nunca loguea ni devuelve contraseñas ni hashes.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<RegisterDto> _registerValidator;
        private readonly IValidator<LoginDto> _loginValidator;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;

        public AuthService(
            IUnitOfWork unitOfWork,
            IValidator<RegisterDto> registerValidator,
            IValidator<LoginDto> loginValidator,
            IPasswordHasher passwordHasher,
            IJwtTokenGenerator jwtTokenGenerator)
        {
            _unitOfWork = unitOfWork;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
            _passwordHasher = passwordHasher;
            _jwtTokenGenerator = jwtTokenGenerator;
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

            await _unitOfWork.Users.AddAsync(user, ct);
            await _unitOfWork.SaveAsync(ct);

            var token = _jwtTokenGenerator.GenerateToken(user);
            return user.ToAuthResponse(token);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default)
        {
            await _loginValidator.ValidateRequestAsync(dto, ct);

            var email = NormalizeEmail(dto.Email);
            var user = await _unitOfWork.Users.GetByEmailAsync(email, ct);

            // Mensaje genérico: no revela si el email existe o si la contraseña es incorrecta.
            if (user is null || !_passwordHasher.Verify(dto.Password, user.PasswordHash))
            {
                throw new UnauthorizedException("Credenciales inválidas.");
            }

            var token = _jwtTokenGenerator.GenerateToken(user);
            return user.ToAuthResponse(token);
        }

        private static string NormalizeEmail(string email)
            => email.Trim().ToLowerInvariant();
    }
}
