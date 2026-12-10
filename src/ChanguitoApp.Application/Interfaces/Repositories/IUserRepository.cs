using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IUserRepository : IGenericRepository<User>
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<User?> GetByIdWithRoleAsync(Guid id, CancellationToken ct = default);
        Task<IEnumerable<User>> GetAllWithRoleAsync(CancellationToken ct = default);
        Task<IEnumerable<User>> GetByNameAsync(string name, CancellationToken ct = default);
        Task<IEnumerable<User>> GetByLastNameAsync(string lastName, CancellationToken ct = default);
        Task<bool> EmailExistsAsync(string email, Guid? excludeUserId = null, CancellationToken ct = default);
    }
}
