using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Repositories;
using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Storage;

namespace ChanguitoApp.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ChanguitoDbContext _context;
        private IDbContextTransaction? _transaction;

        #region Repositorios específicos (lazy)
        private IUserRepository? _users;
        private IRoleRepository? _roles;
        private IShoppingListRepository? _shoppingLists;
        private IShoppingListItemRepository? _shoppingListItems;
        private IReviewRepository? _reviews;
        private IReportRepository? _reports;
        private ICustomCategoryRepository? _customCategories;
        private IProductCustomCategoryRepository? _productCustomCategories;
        private IScheduleRepository? _schedules;
        private IRetailRepository? _retails;
        private IAddressRepository? _addresses;
        private IProductRepository? _products;
        private IPriceRepository? _prices;
        private ICategoryRepository? _categories;
        private IRetailProductRepository? _retailProducts;
        private IImportRunRepository? _importRuns;
        private IRefreshTokenRepository? _refreshTokens;

        #endregion


        public UnitOfWork(ChanguitoDbContext context)
        {
            _context = context;
        }

        #region  Específicos
        public IUserRepository Users => _users ??= new UserRepository(_context);
        public IRoleRepository Roles => _roles ??= new RoleRepository(_context);
        public IShoppingListRepository ShoppingLists => _shoppingLists ??= new ShoppingListRepository(_context);
        public IShoppingListItemRepository ShoppingListItems => _shoppingListItems ??= new ShoppingListItemRepository(_context);
        public IReviewRepository Reviews => _reviews ??= new ReviewRepository(_context);
        public IReportRepository Reports => _reports ??= new ReportRepository(_context);
        public ICustomCategoryRepository CustomCategories => _customCategories ??= new CustomCategoryRepository(_context);
        public IProductCustomCategoryRepository ProductCustomCategories => _productCustomCategories ??= new ProductCustomCategoryRepository(_context);
        public IScheduleRepository Schedules => _schedules ??= new ScheduleRepository(_context);
        public IRetailRepository Retails => _retails ??= new RetailRepository(_context);
        public IAddressRepository Addresses => _addresses ??= new AddressRepository(_context);
        public IProductRepository Products => _products ??= new ProductRepository(_context);
        public IPriceRepository Prices => _prices ??= new PriceRepository(_context);
        public ICategoryRepository Categories => _categories ??= new CategoryRepository(_context);
        public IRetailProductRepository RetailProducts => _retailProducts ??= new RetailProductRepository(_context);
        public IImportRunRepository ImportRuns => _importRuns ??= new ImportRunRepository(_context);
        public IRefreshTokenRepository RefreshTokens => _refreshTokens ??= new RefreshTokenRepository(_context);
        #endregion

        public async Task<int> SaveAsync(CancellationToken ct = default)
            => await _context.SaveChangesAsync(ct);

        public void ClearChangeTracker() => _context.ChangeTracker.Clear();

        public async Task BeginTransactionAsync(CancellationToken ct = default)
        {
            if (_transaction != null) return; // ya hay una abierta
            _transaction = await _context.Database.BeginTransactionAsync(ct);
        }

        public async Task CommitTransactionAsync(CancellationToken ct = default)
        {
            if (_transaction == null) return;
            try
            {
                await _context.SaveChangesAsync(ct);
                await _transaction.CommitAsync(ct);
            }
            catch
            {
                await RollbackTransactionAsync(ct);
                throw;
            }
            finally
            {
                await DisposeTransactionAsync();
            }
        }

        public async Task RollbackTransactionAsync(CancellationToken ct = default)
        {
            if (_transaction == null) return;
            await _transaction.RollbackAsync(ct);
            await DisposeTransactionAsync();
        }

        private async Task DisposeTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        // El DbContext lo libera el contenedor de DI (es Scoped): acá solo la transacción
        public void Dispose()
        {
            _transaction?.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            if (_transaction != null) await _transaction.DisposeAsync();
        }
    }
}