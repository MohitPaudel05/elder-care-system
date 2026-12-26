using ElderCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class HealthVitalsConfiguration : IEntityTypeConfiguration<HealthVitals>
{
    public void Configure(EntityTypeBuilder<HealthVitals> builder)
    {
        builder.ToTable("health_vitals");

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();

        builder.Property(h => h.BloodSugarContext).HasConversion<string>().HasMaxLength(30);

        builder.HasOne(h => h.Visit)
            .WithOne(v => v.Vitals)
            .HasForeignKey<HealthVitals>(h => h.VisitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(h => h.ElderlyId);
        builder.HasIndex(h => h.VisitId).IsUnique();
        builder.HasIndex(h => h.RecordedAt);
    }
}
