using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class RetailProductConfiguration : IEntityTypeConfiguration<RetailProduct>
    {
        public void Configure(EntityTypeBuilder<RetailProduct> builder)
        {
            builder.ToTable("RetailProducts");

            builder.HasKey(rp => rp.Id);

            builder.Property(rp => rp.ExternalId).IsRequired().HasMaxLength(100);
            builder.Property(rp => rp.Ean).HasMaxLength(14);
            builder.Property(rp => rp.RawName).IsRequired().HasMaxLength(300);
            builder.Property(rp => rp.RawBrand).HasMaxLength(150);
            builder.Property(rp => rp.RawQuantity).HasPrecision(18, 4);
            builder.Property(rp => rp.RawUnit).HasMaxLength(20);
            builder.Property(rp => rp.RawPrice).HasPrecision(18, 2);
            builder.Property(rp => rp.LastSeenAt).IsRequired();

            // Un mismo producto externo aparece una sola vez por comercio
            builder.HasIndex(rp => new { rp.RetailId, rp.ExternalId })
                .IsUnique()
                .HasFilter("\"DeletedAt\" IS NULL");

            builder.HasIndex(rp => rp.ProductId);

            //Relacion con Retail 1:N
            builder.HasOne(rp => rp.Retail)
                .WithMany()
                .HasForeignKey(rp => rp.RetailId)
                .OnDelete(DeleteBehavior.Restrict);

            //Relacion con Product 1:N (opcional: null mientras no se asocia)
            builder.HasOne(rp => rp.Product)
                .WithMany()
                .HasForeignKey(rp => rp.ProductId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
