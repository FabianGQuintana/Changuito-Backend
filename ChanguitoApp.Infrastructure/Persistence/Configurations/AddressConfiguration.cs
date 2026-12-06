using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class AddressConfiguration : IEntityTypeConfiguration<Address>
    {
        public void Configure(EntityTypeBuilder<Address> builder)
        {
            builder.ToTable("Addresses");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Latitude).IsRequired().HasMaxLength(50);

            builder.Property(a => a.Longitude).IsRequired().HasMaxLength(50);

            builder.Property(a => a.StreetName).IsRequired().HasMaxLength(100);

            builder.Property(a => a.RetailNumberStreet).IsRequired();

            //Relacion con Retail 1:N
            builder.HasOne(a => a.Retail)
               .WithMany()
               .HasForeignKey(a => a.RetailId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
