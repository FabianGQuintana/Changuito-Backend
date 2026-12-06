using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class PriceConfiguration : IEntityTypeConfiguration<Price>
    {
        public void Configure(EntityTypeBuilder<Price> builder)
        {
            builder.ToTable("Prices");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Value).IsRequired().HasPrecision(18, 2);

            builder.Property(p => p.Source).IsRequired().HasMaxLength(100);

            builder.Property(p => p.Quantity).IsRequired().HasMaxLength(50);

            //Relacion con Retail 1:N
            builder.HasOne(p => p.Retail)
               .WithMany()
               .HasForeignKey(p => p.RetailId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con Product 1:N
            builder.HasOne(p => p.Product)
               .WithMany(pr => pr.Prices)
               .HasForeignKey(p => p.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con Report 1:N - Se configura del lado de la FK (Report.PriceId)
        }
    }
}
