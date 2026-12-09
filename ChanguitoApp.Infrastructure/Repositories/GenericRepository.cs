using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
    {
        protected readonly ChanguitoDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(ChanguitoDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => await _dbSet.FirstOrDefaultAsync(e => e.Id == id, ct);

        public virtual async Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default)
            => await _dbSet.AsNoTracking().ToListAsync(ct);

        public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
            => await _dbSet.AsNoTracking().Where(predicate).ToListAsync(ct);

        public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
            => await _dbSet.AnyAsync(predicate, ct);

        public virtual async Task<List<TDto>> SelectAsync<TDto>(
            Expression<Func<T, TDto>> selector,
            Expression<Func<T, bool>>? predicate = null,
            CancellationToken ct = default)
        {
            IQueryable<T> query = _dbSet.AsNoTracking();

            if (predicate is not null)
            {
                query = query.Where(predicate);
            }

            return await query.Select(selector).ToListAsync(ct);
        }

        public virtual async Task<IEnumerable<T>> GetAllIncludingDeletedAsync(CancellationToken ct = default)
            => await _dbSet.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct);

        public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
        {
            await _dbSet.AddAsync(entity, ct);
            return entity;
        }

        public virtual T Update(T entity)
        {
            _dbSet.Update(entity);
            return entity;
        }

        // Si está borrado lo restaura; si no, lo borra (borrado lógico)
        public virtual async Task<T?> SoftDeleteToggleAsync(Guid id, CancellationToken ct = default)
        {
            // IgnoreQueryFilters para poder encontrar también los ya borrados
            var entity = await _dbSet.IgnoreQueryFilters()
                                     .FirstOrDefaultAsync(e => e.Id == id, ct);

            if (entity == null) return null;

            if (entity.IsDeleted) entity.Restore();
            else entity.MarkAsDeleted();

            // Sin _dbSet.Update: la entidad ya está trackeada
            return entity;
        }
    }
}