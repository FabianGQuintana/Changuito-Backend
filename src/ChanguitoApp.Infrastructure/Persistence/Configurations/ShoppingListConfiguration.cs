using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ShoppingListConfiguration : IEntityTypeConfiguration<ShoppingList>
    {
        public void Configure(EntityTypeBuilder<ShoppingList> builder)
        {
            builder.ToTable("ShoppingLists");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.NameList).IsRequired().HasMaxLength(100);

            builder.Property(s => s.ReferencePrice).IsRequired().HasPrecision(18, 2);

            //Relacion con User 1:N - User no tiene coleccion de ShoppingLists
            builder.HasOne(s => s.User)
               .WithMany()
               .HasForeignKey(s => s.UserId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con ShoppingListItem 1:N - Se configura del lado de la FK (ShoppingListItem.ShoppingListId)
        }
    }
}
