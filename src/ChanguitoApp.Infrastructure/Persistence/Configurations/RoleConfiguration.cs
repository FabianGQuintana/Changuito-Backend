using ChanguitoApp.Domain.Entities;
using ChanguitoApp.Domain.Enums;
using ChanguitoApp.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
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

            // Roles de sistema: el registro público necesita que el rol User exista.
            // Riesgo: si la base ya tuviera filas en Roles, este seed puede chocar
            // con el índice único. En desarrollo se puede recrear la DB.
            builder.HasData(
                new Role
                {
                    Id = RoleSeed.AdminId,
                    NameRol = UserRole.Admin,
                    Description = "Administrador del sistema",
                    CreatedAt = RoleSeed.CreatedAt
                },
                new Role
                {
                    Id = RoleSeed.UserId,
                    NameRol = UserRole.User,
                    Description = "Usuario estándar",
                    CreatedAt = RoleSeed.CreatedAt
                });

            //Relacion con User N:1- No es necesaria en ambos lados, lo ideal es dejarlo del lado de la FK, en User en este caso
            //builder.HasMany(r => r.Users)
              //     .WithOne(u => u.Role)
                //   .HasForeignKey(u => u.RoleId)
                  // .OnDelete(DeleteBehavior.Restrict);

        }
    }
}
