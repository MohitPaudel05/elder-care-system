using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class NurseProfileConfiguration : IEntityTypeConfiguration<NurseProfile>
{
    public void Configure(EntityTypeBuilder<NurseProfile> builder)
    {
        builder.ToTable("nurse_profiles");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();

        builder.Property(n => n.LicenseNumber).HasMaxLength(50).IsRequired();
        builder.Property(n => n.Qualification).HasMaxLength(100).IsRequired();
        builder.Property(n => n.Specialization).HasMaxLength(100);
        builder.Property(n => n.ServiceArea).HasMaxLength(200).IsRequired();
        builder.Property(n => n.Bio).HasMaxLength(500);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => n.UserId).IsUnique();
        builder.HasIndex(n => n.LicenseNumber).IsUnique();
    }
}
