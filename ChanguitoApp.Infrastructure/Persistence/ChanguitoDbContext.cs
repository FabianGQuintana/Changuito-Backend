using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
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

        #endregion


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        }
    }
}
