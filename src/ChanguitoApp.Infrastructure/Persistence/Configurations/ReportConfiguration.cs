using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ReportConfiguration : IEntityTypeConfiguration<Report>
    {
        public void Configure(EntityTypeBuilder<Report> builder)
        {
            builder.ToTable("Reports");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.Status).IsRequired().HasConversion<string>();
            builder.HasIndex(r => r.Status);

            builder.Property(r => r.Description).HasMaxLength(1000);

            builder.Property(r => r.NewValue).IsRequired().HasPrecision(18, 2);

            // Un usuario no puede tener más de un reporte Pendiente para el mismo precio (refuerzo en DB).
            builder.HasIndex(r => new { r.UserId, r.PriceId })
                .IsUnique()
                .HasFilter("\"Status\" = 'Pending' AND \"DeletedAt\" IS NULL")
                .HasDatabaseName("IX_Reports_UserId_PriceId_Pending");

            builder.Property(r => r.ResolvedAtUtc);
            builder.HasIndex(r => r.ResolvedAtUtc);

            builder.Property(r => r.ResolutionNote).HasMaxLength(1000);

            // Relacion con User 1:N (usuario que reporta)
            builder.HasOne(r => r.User)
                .WithMany(u => u.Reports)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relacion con Price 1:N (precio reportado)
            builder.HasOne(r => r.Price)
                .WithMany(p => p.Reports)
                .HasForeignKey(r => r.PriceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relacion opcional con el Admin que resolvió el reporte
            builder.HasOne(r => r.ResolvedByUser)
                .WithMany()
                .HasForeignKey(r => r.ResolvedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relacion opcional con el nuevo Price creado al aprobar el reporte
            builder.HasOne(r => r.GeneratedPrice)
                .WithMany()
                .HasForeignKey(r => r.GeneratedPriceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
