using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class RetailConfiguration : IEntityTypeConfiguration<Retail>
    {
        public void Configure(EntityTypeBuilder<Retail> builder)
        {
            builder.ToTable("Retails");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.Name).IsRequired().HasMaxLength(100);

            builder.Property(r => r.Zone).IsRequired().HasMaxLength(100);

            builder.Property(r => r.DataSource).HasMaxLength(100);

            builder.Property(r => r.URL).HasMaxLength(500);

            builder.Property(r => r.Chain).HasMaxLength(100);

            // Id de la sucursal en la fuente externa (ej. "SEPA:10-3-561"), único entre los activos
            builder.Property(r => r.ExternalId).HasMaxLength(100);
            builder.HasIndex(r => r.ExternalId)
                .IsUnique()
                .HasFilter("\"ExternalId\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            //Relacion con Schedule 1:N - Se configura del lado de la FK (Schedule.RetailId)
            //Relacion con Review 1:N - Se configura del lado de la FK (Review.RetailId)
            //Relacion con Address 1:N - Se configura del lado de la FK (Address.RetailId)
            //Relacion con Price 1:N - Se configura del lado de la FK (Price.RetailId)
        }
    }
}
