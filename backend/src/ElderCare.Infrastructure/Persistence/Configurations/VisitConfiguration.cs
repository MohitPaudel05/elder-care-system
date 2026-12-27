using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class VisitConfiguration : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.ToTable("visits");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();

        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(30).IsRequired().IsConcurrencyToken();
        builder.Property(v => v.GeneralCondition).HasMaxLength(500);
        builder.Property(v => v.Observations).HasMaxLength(2000);
        builder.Property(v => v.AttentionDetails).HasMaxLength(1000);

        builder.HasOne(v => v.Elderly)
            .WithMany(e => e.Visits)
            .HasForeignKey(v => v.ElderlyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(v => v.NurseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<NurseAssignment>()
            .WithMany()
            .HasForeignKey(v => v.AssignmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(v => v.ElderlyId);
        builder.HasIndex(v => v.NurseId);
        builder.HasIndex(v => v.ScheduledDate);
        builder.HasIndex(v => v.Status);

        builder.HasQueryFilter(v => !v.Elderly.IsDeleted);
    }
}
