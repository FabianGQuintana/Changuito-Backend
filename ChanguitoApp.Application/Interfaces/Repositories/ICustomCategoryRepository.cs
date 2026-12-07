using ChanguitoApp.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface ICustomCategoryRepository : IGenericRepository<CustomCategory>
    {
        Task<IEnumerable<CustomCategory>> GetByUserAsync(Guid userId, CancellationToken ct = default);
        Task<CustomCategory?> GetByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct = default);
        Task<CustomCategory?> GetByIdWithProductsAsync(Guid id, Guid userId, CancellationToken ct = default);
        Task<bool> NameExistsForUserAsync(Guid userId, string name, Guid? excludeId = null, CancellationToken ct = default);
    }
}
