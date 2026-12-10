using ChanguitoApp.Application.DTOs.Role;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IRoleService
    {
        Task<RoleResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<RoleResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<RoleResponseDto> CreateAsync(CreateRoleDto dto, CancellationToken ct = default);
        Task<RoleResponseDto> UpdateAsync(Guid id, UpdateRoleDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
