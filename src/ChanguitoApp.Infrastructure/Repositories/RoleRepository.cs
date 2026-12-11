using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class RoleRepository : GenericRepository<Role>, IRoleRepository
    {
        public RoleRepository(ChanguitoDbContext context) : base(context) { }

        public async Task<Role?> GetByNameAsync(UserRole name, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(r => r.NameRol == name, ct);
    }
}
