using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Reflection;


namespace ChanguitoApp.Infrastructure.Persistence
{
    public class ChanguitoDbContext : DbContext
    {
        public ChanguitoDbContext(DbContextOptions<ChanguitoDbContext> options)
        : base(options)
        { }

        #region DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<ShoppingList> ShoppingLists { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<Retail> Retails { get; set; }
        public DbSet<ShoppingListItem> ShoppingListItems { get; set; }
        public DbSet<ProductCustomCategory> ProductCustomCategories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Price> Prices { get; set; }
        public DbSet<CustomCategory> CustomCategories { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Address> Addresses { get; set; }
        public DbSet<RetailProduct> RetailProducts { get; set; }
        public DbSet<ImportRun> ImportRuns { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        #endregion


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            // Filtro global de soft delete para toda entidad que herede de BaseEntity
            foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                         .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
            {
                var param = Expression.Parameter(entityType.ClrType, "e");
                var deletedAt = Expression.Property(param, nameof(BaseEntity.DeletedAt));
                var isNull = Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTime?)));
                var lambda = Expression.Lambda(isNull, param);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }

        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                if (entry.State == EntityState.Added)
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                else if (entry.State == EntityState.Modified)
                    entry.Entity.LastModifiedAt = DateTime.UtcNow;
            }
            return base.SaveChangesAsync(ct);
        }
    }
}
