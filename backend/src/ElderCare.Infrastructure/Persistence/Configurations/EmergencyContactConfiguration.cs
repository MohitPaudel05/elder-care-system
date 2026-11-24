using ElderCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class EmergencyContactConfiguration : IEntityTypeConfiguration<EmergencyContact>
{
    public void Configure(EntityTypeBuilder<EmergencyContact> builder)
    {
        builder.ToTable("emergency_contacts");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.Property(e => e.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.Property(e => e.Relationship).HasMaxLength(50).IsRequired();
        builder.Property(e => e.IsPrimary).IsRequired();
        builder.Property(e => e.Priority).IsRequired();

        builder.HasOne(e => e.Elderly)
            .WithMany(e => e.EmergencyContacts)
            .HasForeignKey(e => e.ElderlyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.ElderlyId);
    }
}
