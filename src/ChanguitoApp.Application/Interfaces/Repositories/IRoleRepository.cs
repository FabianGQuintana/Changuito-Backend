using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IRoleRepository : IGenericRepository<Role>
    {
        Task<Role?> GetByNameAsync(UserRole name, CancellationToken ct = default);
    }
}
