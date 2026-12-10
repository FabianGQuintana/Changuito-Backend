using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.ToTable("Reviews");

            builder.HasKey(rv => rv.Id);

            builder.Property(rv => rv.Commentary).HasMaxLength(1000);

            builder.Property(rv => rv.Score).IsRequired();

            //Relacion con User 1:N - User no tiene coleccion de Reviews
            builder.HasOne(rv => rv.User)
               .WithMany()
               .HasForeignKey(rv => rv.UserId)
               .OnDelete(DeleteBehavior.Restrict);

            //Relacion con Retail 1:N
            builder.HasOne(rv => rv.Retail)
               .WithMany(r => r.Reviews)
               .HasForeignKey(rv => rv.RetailId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
