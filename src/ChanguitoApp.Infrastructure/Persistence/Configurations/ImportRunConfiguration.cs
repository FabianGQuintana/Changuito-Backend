using ChanguitoApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChanguitoApp.Infrastructure.Persistence.Configurations
{
    public class ImportRunConfiguration : IEntityTypeConfiguration<ImportRun>
    {
        public void Configure(EntityTypeBuilder<ImportRun> builder)
        {
            builder.ToTable("ImportRuns");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.Source).IsRequired().HasMaxLength(100);
            builder.Property(r => r.StartedAt).IsRequired();

            // Se guarda como texto para que sea legible en pgAdmin
            builder.Property(r => r.RunStatus)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(30);

            builder.Property(r => r.ErrorMessage).HasMaxLength(2000);

            builder.Property(r => r.SourceVersion).HasMaxLength(500);

            builder.HasIndex(r => r.StartedAt);
        }
    }
}
