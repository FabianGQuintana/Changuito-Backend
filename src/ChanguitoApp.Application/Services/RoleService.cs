using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Role;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using ChanguitoApp.Domain.Enums;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Servicio de roles. La lectura está disponible para usuarios autenticados;
    /// la escritura es solo para Admin.
    /// </summary>
    public class RoleService : IRoleService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateRoleDto> _createValidator;
        private readonly IValidator<UpdateRoleDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public RoleService(
            IUnitOfWork unitOfWork,
            IValidator<CreateRoleDto> createValidator,
            IValidator<UpdateRoleDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<RoleResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var role = await _unitOfWork.Roles.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Rol", id);

            return role.ToDto();
        }

        public async Task<List<RoleResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var roles = await _unitOfWork.Roles.GetAllAsync(ct);
            return roles.ToDtoList();
        }

        public async Task<RoleResponseDto> CreateAsync(CreateRoleDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _createValidator.ValidateRequestAsync(dto, ct);

            var existing = await _unitOfWork.Roles.GetByNameAsync(dto.NameRol, ct);
            if (existing is not null)
            {
                throw new ConflictException("Ya existe un rol con ese nombre.");
            }

            var role = dto.ToEntity();
            await _unitOfWork.Roles.AddAsync(role, ct);
            await _unitOfWork.SaveAsync(ct);

            return role.ToDto();
        }

        public async Task<RoleResponseDto> UpdateAsync(Guid id, UpdateRoleDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var role = await _unitOfWork.Roles.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Rol", id);

            var existing = await _unitOfWork.Roles.GetByNameAsync(dto.NameRol, ct);
            if (existing is not null && existing.Id != id)
            {
                throw new ConflictException("Ya existe otro rol con ese nombre.");
            }

            role.ApplyUpdate(dto);
            _unitOfWork.Roles.Update(role);
            await _unitOfWork.SaveAsync(ct);

            return role.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAdmin();

            var role = await _unitOfWork.Roles.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Rol", id);

            if (role.NameRol is UserRole.Admin or UserRole.User)
            {
                throw new ConflictException("Los roles de sistema (Admin y User) no se pueden eliminar.");
            }

            var users = await _unitOfWork.Users.FindAsync(u => u.RoleId == id, ct);
            if (users.Any())
            {
                throw new ConflictException("No se puede eliminar un rol que tiene usuarios asignados.");
            }

            var deleted = await _unitOfWork.Roles.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Rol", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
