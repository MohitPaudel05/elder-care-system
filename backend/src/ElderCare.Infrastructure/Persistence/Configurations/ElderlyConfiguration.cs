using ElderCare.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class ElderlyConfiguration : IEntityTypeConfiguration<Elderly>
{
    public void Configure(EntityTypeBuilder<Elderly> builder)
    {
        builder.ToTable("elderly");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.FullName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Gender).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Address).HasMaxLength(300).IsRequired();
        builder.Property(e => e.BloodGroup).HasMaxLength(5);
        builder.Property(e => e.MedicalConditions).HasMaxLength(2000);
        builder.Property(e => e.Allergies).HasMaxLength(1000);
        builder.Property(e => e.Medications).HasMaxLength(2000);

        // Soft-deleted parents disappear from every query automatically
        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}