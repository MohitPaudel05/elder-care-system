using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class NurseAssignmentConfiguration : IEntityTypeConfiguration<NurseAssignment>
{
    public void Configure(EntityTypeBuilder<NurseAssignment> builder)
    {
        builder.ToTable("nurse_assignments");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.RecurringDays).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Notes).HasMaxLength(500);

        builder.HasOne(a => a.Elderly)
            .WithMany(e => e.NurseAssignments)
            .HasForeignKey(a => a.ElderlyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.NurseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.ElderlyId);
        builder.HasIndex(a => a.NurseId);
        builder.HasIndex(a => a.IsActive);

        builder.HasQueryFilter(a => !a.Elderly.IsDeleted);
    }
}
