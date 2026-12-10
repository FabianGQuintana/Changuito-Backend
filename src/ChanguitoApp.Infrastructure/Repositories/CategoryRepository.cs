using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
    {
        public CategoryRepository(ChanguitoDbContext context) : base(context) { }

        #region Consultas base (privadas)

        // Centraliza el Include para no repetirlo en cada consulta con relaciones
        private IQueryable<Category> GetWithProductsQuery()
        {
            return _dbSet.Include(c => c.Products);
        }

        #endregion

        #region Consultas por atributos

        // Busca una categoría por nombre exacto (sin distinguir mayúsculas/minúsculas)
        public async Task<Category?> GetByNameAsync(string name, CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .FirstOrDefaultAsync(c => EF.Functions.ILike(c.Name, name), ct);
        }

        // Verifica si ya existe otra categoría con el mismo nombre (útil al crear o editar)
        public async Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken ct = default)
        {
            return await _dbSet
                .AnyAsync(c => EF.Functions.ILike(c.Name, name)
                               && (excludeId == null || c.Id != excludeId), ct);
        }

        // Buscador parcial por nombre para el catálogo
        public async Task<IEnumerable<Category>> SearchByNameAsync(string text, CancellationToken ct = default)
        {
            return await _dbSet
                .AsNoTracking()
                .Where(c => EF.Functions.ILike(c.Name, $"%{text}%"))
                .OrderBy(c => c.Name)
                .ToListAsync(ct);
        }

        #endregion

        #region Consultas con relaciones

        // Trae una categoría con sus productos (con tracking, por si el Service la modifica)
        public async Task<Category?> GetByIdWithProductsAsync(Guid id, CancellationToken ct = default)
        {
            return await GetWithProductsQuery()
                .FirstOrDefaultAsync(c => c.Id == id, ct);
        }

        // Listado completo de categorías con sus productos (solo lectura)
        public async Task<IEnumerable<Category>> GetAllWithProductsAsync(CancellationToken ct = default)
        {
            return await GetWithProductsQuery()
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync(ct);
        }

        // Verifica si tiene productos activos (el filtro global de ChanguitoDbContext ya excluye los borrados)
        public async Task<bool> HasActiveProductsAsync(Guid categoryId, CancellationToken ct = default)
        {
            return await _context.Products
                .AnyAsync(p => p.CategoryId == categoryId, ct);
        }

        #endregion
    }
}