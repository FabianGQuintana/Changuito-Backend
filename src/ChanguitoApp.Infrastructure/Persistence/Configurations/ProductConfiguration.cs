using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Image).IsRequired().HasMaxLength(500);

            builder.Property(p => p.Description).HasMaxLength(1000);

            builder.Property(p => p.UnitOfMeasurement).IsRequired().HasMaxLength(20);

            builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
            builder.HasIndex(p => p.Name);

            builder.Property(p => p.Brand).IsRequired().HasMaxLength(100);

            // EAN único solo entre los productos que tienen código y están activos
            builder.Property(p => p.Ean).HasMaxLength(14);
            builder.HasIndex(p => p.Ean)
                .IsUnique()
                .HasFilter("\"Ean\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            //Relacion con Category 1:N
            builder.HasOne(p => p.Category)
               .WithMany(c => c.Products)
               .HasForeignKey(p => p.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con Price 1:N - Se configura del lado de la FK (Price.ProductId)
            //Relacion con ShoppingListItem 1:N - Se configura del lado de la FK (ShoppingListItem.ProductId)
            //Relacion con ProductCustomCategory 1:N - Se configura del lado de la FK (ProductCustomCategory.ProductId)
        }
    }
}
