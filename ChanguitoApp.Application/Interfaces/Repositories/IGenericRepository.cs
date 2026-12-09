using ChanguitoApp.Domain.Entities;
using System.Linq.Expressions;

namespace ChanguitoApp.Application.Interfaces.Repositories
{
    public interface IGenericRepository<T> where T : BaseEntity
    {
        // Lectura (respeta el filtro global: no devuelve borrados)
        Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default);
        Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

        // Proyección directa a DTO en la consulta (evita Includes innecesarios en listados)
        Task<List<TDto>> SelectAsync<TDto>(
            Expression<Func<T, TDto>> selector,
            Expression<Func<T, bool>>? predicate = null,
            CancellationToken ct = default);

        // Lectura incluyendo borrados (para admin)
        Task<IEnumerable<T>> GetAllIncludingDeletedAsync(CancellationToken ct = default);

        // Escritura (el guardado real lo hace UnitOfWork.SaveAsync)
        Task<T> AddAsync(T entity, CancellationToken ct = default);
        T Update(T entity);
        Task<T?> SoftDeleteToggleAsync(Guid id, CancellationToken ct = default);
    }
}