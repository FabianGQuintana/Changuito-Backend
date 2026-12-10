using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ProductCustomCategoryConfiguration : IEntityTypeConfiguration<ProductCustomCategory>
    {
        public void Configure(EntityTypeBuilder<ProductCustomCategory> builder)
        {
            builder.ToTable("ProductCustomCategories");

            builder.HasKey(pc => pc.Id);

            builder.HasIndex(pc => new { pc.CustomCategoryId, pc.ProductId }).IsUnique();

            //Relacion con CustomCategory N:1 - Cascade: sin la categoria personalizada el registro intermedio no tiene sentido
            builder.HasOne(pc => pc.CustomCategory)
               .WithMany(c => c.Products)
               .HasForeignKey(pc => pc.CustomCategoryId)
               .OnDelete(DeleteBehavior.Cascade);

            //Relacion con Product N:1 - Cascade: sin el producto el registro intermedio no tiene sentido
            builder.HasOne(pc => pc.Product)
               .WithMany(p => p.CustomCategories)
               .HasForeignKey(pc => pc.ProductId)
               .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
