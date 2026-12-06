using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder) 
        {
            builder.ToTable("Roles");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.NameRol).IsRequired().HasMaxLength(50).HasConversion<string>();
            builder.HasIndex(r => r.NameRol).IsUnique();

            builder.Property(r => r.Description).HasMaxLength(500);

            //Relacion con User N:1- No es necesaria en ambos lados, lo ideal es dejarlo del lado de la FK, en User en este caso
            //builder.HasMany(r => r.Users)
              //     .WithOne(u => u.Role)
                //   .HasForeignKey(u => u.RoleId)
                  // .OnDelete(DeleteBehavior.Restrict);

        }
    }
}
