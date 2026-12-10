using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class CustomCategoryConfiguration : IEntityTypeConfiguration<CustomCategory>
    {
        public void Configure(EntityTypeBuilder<CustomCategory> builder)
        {
            builder.ToTable("CustomCategories");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name).IsRequired().HasMaxLength(50);
            builder.HasIndex(c => new { c.UserId, c.Name }).IsUnique();

            //Relacion con User 1:N
            builder.HasOne(c => c.User)
               .WithMany(u => u.CustomCategories)
               .HasForeignKey(c => c.UserId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con ProductCustomCategory 1:N - Se configura del lado de la FK (ProductCustomCategory.CustomCategoryId)
        }
    }
}
