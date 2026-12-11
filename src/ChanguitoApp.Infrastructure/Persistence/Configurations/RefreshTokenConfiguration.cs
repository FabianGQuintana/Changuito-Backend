using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("RefreshTokens");

            builder.HasKey(rt => rt.Id);

            builder.Property(rt => rt.TokenHash)
                .IsRequired()
                .HasMaxLength(64);
            builder.HasIndex(rt => rt.TokenHash).IsUnique();

            builder.Property(rt => rt.ExpiresAtUtc).IsRequired();

            builder.Property(rt => rt.ReplacedByTokenHash)
                .HasMaxLength(64);

            builder.Property(rt => rt.RevocationReason)
                .HasMaxLength(200);

            builder.HasIndex(rt => new { rt.UserId, rt.RevokedAtUtc, rt.ExpiresAtUtc });

            builder.HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
