using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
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

            builder.Property(r => r.Description).HasMaxLength(1000);

            builder.Property(r => r.NewValue).IsRequired().HasPrecision(18, 2);

            //Relacion con User 1:N
            builder.HasOne(r => r.User)
               .WithMany(u => u.Reports)
               .HasForeignKey(r => r.UserId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con Price 1:N
            builder.HasOne(r => r.Price)
               .WithMany(p => p.Reports)
               .HasForeignKey(r => r.PriceId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
