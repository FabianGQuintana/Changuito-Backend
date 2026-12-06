using Microsoft.EntityFrameworkCore;
using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
    {
        public void Configure(EntityTypeBuilder<Schedule> builder)
        {
            builder.ToTable("Schedules");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.Day).IsRequired().HasConversion<string>();

            builder.Property(s => s.Opening).IsRequired();

            builder.Property(s => s.Closing).IsRequired();

            //Relacion con Retail 1:N
            builder.HasOne(s => s.Retail)
               .WithMany(r => r.Schedules)
               .HasForeignKey(s => s.RetailId)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
