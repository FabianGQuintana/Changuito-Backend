using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ShoppingListItemConfiguration : IEntityTypeConfiguration<ShoppingListItem>
    {
        public void Configure(EntityTypeBuilder<ShoppingListItem> builder)
        {
            builder.ToTable("ShoppingListItems");

            builder.HasKey(i => i.Id);

            builder.Property(i => i.Amount).IsRequired().HasPrecision(18, 2);

            //Relacion con ShoppingList N:1 - Cascade: el item no existe sin su lista
            builder.HasOne(i => i.ShoppingList)
               .WithMany(s => s.Items)
               .HasForeignKey(i => i.ShoppingListId)
               .OnDelete(DeleteBehavior.Cascade);

            //Relacion con Product N:1
            builder.HasOne(i => i.Product)
               .WithMany(p => p.ShoppingListItems)
               .HasForeignKey(i => i.ProductId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
