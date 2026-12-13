using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.User;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Enums;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Servicio de usuarios. El alta y el listado son solo para Admin;
    /// la lectura/edición/borrado de un usuario propio también está permitida.
    /// </summary>
    public class UserService : IUserService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateUserDto> _createValidator;
        private readonly IValidator<UpdateUserDto> _updateValidator;
        private readonly IValidator<UpdateUserRoleDto> _updateRoleValidator;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ICurrentUserService _currentUser;
        private readonly TimeProvider _timeProvider;

        public UserService(
            IUnitOfWork unitOfWork,
            IValidator<CreateUserDto> createValidator,
            IValidator<UpdateUserDto> updateValidator,
            IValidator<UpdateUserRoleDto> updateRoleValidator,
            IPasswordHasher passwordHasher,
            ICurrentUserService currentUser,
            TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _updateRoleValidator = updateRoleValidator;
            _passwordHasher = passwordHasher;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<UserResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var currentUserId = _currentUser.EnsureAuthenticated();
            var user = await _unitOfWork.Users.GetByIdWithRoleAsync(id, ct)
                ?? throw NotFoundException.For("Usuario", id);

            if (currentUserId != user.Id && !_currentUser.IsAdmin())
            {
                throw new ForbiddenException("No tiene permiso para acceder a este usuario.");
            }

            return user.ToDto();
        }

        public async Task<List<UserResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var users = await _unitOfWork.Users.GetAllWithRoleAsync(ct);
            return users.ToDtoList();
        }

        public async Task<UserResponseDto> CreateAsync(CreateUserDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var email = NormalizeEmail(dto.Email);
            if (await _unitOfWork.Users.EmailExistsAsync(email, null, ct))
            {
                throw new ConflictException("El correo electrónico ya está registrado.");
            }

            var role = dto.RoleId.HasValue
                ? await _unitOfWork.Roles.GetByIdAsync(dto.RoleId.Value, ct)
                    ?? throw new NotFoundException("El rol indicado no existe.")
                : await _unitOfWork.Roles.GetByNameAsync(UserRole.User, ct)
                    ?? throw new ConflictException("El rol por defecto 'User' no está configurado.");

            var passwordHash = _passwordHasher.Hash(dto.Password);
            var user = dto.ToEntity(passwordHash);
            user.Email = email;
            user.RoleId = role.Id;
            user.Role = role;

            await _unitOfWork.Users.AddAsync(user, ct);
            await _unitOfWork.SaveAsync(ct);

            return user.ToDto();
        }

        public async Task<UserResponseDto> UpdateAsync(Guid id, UpdateUserDto dto, CancellationToken ct = default)
        {
            var currentUserId = _currentUser.EnsureAuthenticated();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var user = await _unitOfWork.Users.GetByIdWithRoleAsync(id, ct)
                ?? throw NotFoundException.For("Usuario", id);

            if (currentUserId != user.Id && !_currentUser.IsAdmin())
            {
                throw new ForbiddenException("No tiene permiso para modificar este usuario.");
            }

            var email = NormalizeEmail(dto.Email);
            if (await _unitOfWork.Users.EmailExistsAsync(email, id, ct))
            {
                throw new ConflictException("El correo electrónico ya está registrado por otro usuario.");
            }

            user.ApplyUpdate(dto);
            user.Email = email;

            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveAsync(ct);

            return user.ToDto();
        }

        public async Task<UserResponseDto> UpdateRoleAsync(Guid id, UpdateUserRoleDto dto, CancellationToken ct = default)
        {
            var currentUserId = _currentUser.EnsureAdmin();
            await _updateRoleValidator.ValidateRequestAsync(dto, ct);

            var user = await _unitOfWork.Users.GetByIdWithRoleAsync(id, ct)
                ?? throw NotFoundException.For("Usuario", id);

            var newRole = await _unitOfWork.Roles.GetByNameAsync(dto.Role, ct)
                ?? throw new NotFoundException($"El rol '{dto.Role}' no existe.");

            if (user.RoleId == newRole.Id)
            {
                return user.ToDto();
            }

            var currentRoleName = user.Role?.NameRol;
            var isDemotingAdmin = currentRoleName == UserRole.Admin && dto.Role != UserRole.Admin;

            if (isDemotingAdmin && currentUserId == user.Id)
            {
                throw new ConflictException("Un administrador no puede quitarse su propio rol de administrador.");
            }

            if (isDemotingAdmin)
            {
                var adminRole = await _unitOfWork.Roles.GetByNameAsync(UserRole.Admin, ct)
                    ?? throw new NotFoundException("El rol 'Admin' no existe.");
                var admins = await _unitOfWork.Users.FindAsync(u => u.RoleId == adminRole.Id, ct);
                if (!admins.Any(u => u.Id != user.Id))
                {
                    throw new ConflictException("No se puede quitar el rol Admin porque el sistema quedaría sin administradores.");
                }
            }

            user.RoleId = newRole.Id;
            user.Role = newRole;
            _unitOfWork.Users.Update(user);

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            var activeTokens = await _unitOfWork.RefreshTokens.GetActiveByUserIdAsync(user.Id, utcNow, ct);
            foreach (var token in activeTokens)
            {
                token.Revoke(utcNow, "Revoked due to role change");
                _unitOfWork.RefreshTokens.Update(token);
            }

            await _unitOfWork.SaveAsync(ct);

            return user.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var currentUserId = _currentUser.EnsureAuthenticated();
            var user = await _unitOfWork.Users.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Usuario", id);

            if (currentUserId != user.Id && !_currentUser.IsAdmin())
            {
                throw new ForbiddenException("No tiene permiso para eliminar este usuario.");
            }

            var deleted = await _unitOfWork.Users.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Usuario", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }

        private static string NormalizeEmail(string email)
            => email.Trim().ToLowerInvariant();
    }
}
