using ChanguitoApp.Application.DTOs.User;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IUserService
    {
        Task<UserResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<UserResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<UserResponseDto> CreateAsync(CreateUserDto dto, CancellationToken ct = default);
        Task<UserResponseDto> UpdateAsync(Guid id, UpdateUserDto dto, CancellationToken ct = default);
        Task<UserResponseDto> UpdateRoleAsync(Guid id, UpdateUserRoleDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
