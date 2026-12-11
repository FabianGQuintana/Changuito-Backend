using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface ICategoryRepository : IGenericRepository<Category>
    {
        Task<Category?> GetByNameAsync(string name, CancellationToken ct = default);
        Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken ct = default);
        Task<IEnumerable<Category>> SearchByNameAsync(string text, CancellationToken ct = default);
        Task<Category?> GetByIdWithProductsAsync(Guid id, CancellationToken ct = default);
        Task<IEnumerable<Category>> GetAllWithProductsAsync(CancellationToken ct = default);
        Task<bool> HasActiveProductsAsync(Guid categoryId, CancellationToken ct = default);
    }
}
