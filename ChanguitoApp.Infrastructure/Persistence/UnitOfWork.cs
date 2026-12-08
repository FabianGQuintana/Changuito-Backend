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

        // Repositorios específicos (lazy)
        private IUserRepository? _users;
        private IRoleRepository? _roles;
        private IShoppingListRepository? _shoppingLists;
        private IShoppingListItemRepository? _shoppingListItems;
        private IReviewRepository? _reviews;
        private IReportRepository? _reports;
        private ICustomCategoryRepository? _customCategories;
        private IProductCustomCategoryRepository? _productCustomCategories;

        // Repositorios genéricos (lazy)
        private IGenericRepository<Schedule>? _schedules;
        private IGenericRepository<Retail>? _retails;
        private IGenericRepository<Address>? _addresses;
        private IGenericRepository<Product>? _products;
        private IGenericRepository<Price>? _prices;
        private IGenericRepository<Category>? _categories;

        public UnitOfWork(ChanguitoDbContext context)
        {
            _context = context;
        }

        // Específicos
        public IUserRepository Users => _users ??= new UserRepository(_context);
        public IRoleRepository Roles => _roles ??= new RoleRepository(_context);
        public IShoppingListRepository ShoppingLists => _shoppingLists ??= new ShoppingListRepository(_context);
        public IShoppingListItemRepository ShoppingListItems => _shoppingListItems ??= new ShoppingListItemRepository(_context);
        public IReviewRepository Reviews => _reviews ??= new ReviewRepository(_context);
        public IReportRepository Reports => _reports ??= new ReportRepository(_context);
        public ICustomCategoryRepository CustomCategories => _customCategories ??= new CustomCategoryRepository(_context);
        public IProductCustomCategoryRepository ProductCustomCategories => _productCustomCategories ??= new ProductCustomCategoryRepository(_context);

        // Genéricos
        public IGenericRepository<Schedule> Schedules => _schedules ??= new GenericRepository<Schedule>(_context);
        public IGenericRepository<Retail> Retails => _retails ??= new GenericRepository<Retail>(_context);
        public IGenericRepository<Address> Addresses => _addresses ??= new GenericRepository<Address>(_context);
        public IGenericRepository<Product> Products => _products ??= new GenericRepository<Product>(_context);
        public IGenericRepository<Price> Prices => _prices ??= new GenericRepository<Price>(_context);
        public IGenericRepository<Category> Categories => _categories ??= new GenericRepository<Category>(_context);

        public async Task<int> SaveAsync(CancellationToken ct = default)
            => await _context.SaveChangesAsync(ct);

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