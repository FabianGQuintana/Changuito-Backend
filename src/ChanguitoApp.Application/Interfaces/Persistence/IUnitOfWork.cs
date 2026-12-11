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
        IScheduleRepository Schedules { get; }
        IRetailRepository Retails { get; }
        IAddressRepository Addresses { get; }
        IProductRepository Products { get; }
        IPriceRepository Prices { get; }
        ICategoryRepository Categories { get; }
        IRetailProductRepository RetailProducts { get; }
        IImportRunRepository ImportRuns { get; }
        IRefreshTokenRepository RefreshTokens { get; }

        #endregion


        Task<int> SaveAsync(CancellationToken ct = default);
         
        // Transacciones explícitas (para operaciones de varios pasos)
        Task BeginTransactionAsync(CancellationToken ct = default);
        Task CommitTransactionAsync(CancellationToken ct = default);
        Task RollbackTransactionAsync(CancellationToken ct = default);

        // Suelta todas las entidades trackeadas. Lo usan las cargas masivas entre lotes
        // para que la memoria no crezca con cada SaveAsync.
        void ClearChangeTracker();
    }
}