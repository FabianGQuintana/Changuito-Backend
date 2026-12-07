using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;

namespace ChanguitoApp.Application.Interfaces
{
    public interface IUnitOfWork : IDisposable, IAsyncDisposable
    {
        #region Repositorios específicos
        IUserRepository Users { get; }
        IRoleRepository Roles { get; }
        IShoppingListRepository ShoppingLists { get; }
        IShoppingListItemRepository ShoppingListItems { get; }
        IReviewRepository Reviews { get; }
        IReportRepository Reports { get; }
        ICustomCategoryRepository CustomCategories { get; }
        IProductCustomCategoryRepository ProductCustomCategories { get; }
        #endregion

        #region Repositorios genéricos (pendientes de repositorio propio)
        IGenericRepository<Schedule> Schedules { get; }
        IGenericRepository<Retail> Retails { get; }
        IGenericRepository<Address> Addresses { get; }
        IGenericRepository<Product> Products { get; }
        IGenericRepository<Price> Prices { get; }
        IGenericRepository<Category> Categories { get; }
        #endregion

        Task<int> SaveAsync(CancellationToken ct = default);
         
        // Transacciones explícitas (para operaciones de varios pasos)
        Task BeginTransactionAsync(CancellationToken ct = default);
        Task CommitTransactionAsync(CancellationToken ct = default);
        Task RollbackTransactionAsync(CancellationToken ct = default);
    }
}