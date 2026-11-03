using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class FamilyElderlyConfiguration : IEntityTypeConfiguration<FamilyElderly>
{
    public void Configure(EntityTypeBuilder<FamilyElderly> builder)
    {
        builder.ToTable("family_elderly");

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();

        builder.Property(f => f.Relation).HasMaxLength(50).IsRequired();

        builder.HasOne(f => f.Elderly)
            .WithMany(e => e.Links)
            .HasForeignKey(f => f.ElderlyId)
            .OnDelete(DeleteBehavior.Cascade);

        // The Domain project cannot see ApplicationUser, so the link to users is declared here
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // The same user cannot be linked to the same parent twice
        builder.HasIndex(f => new { f.ElderlyId, f.UserId }).IsUnique();
        builder.HasIndex(f => f.UserId);

        // Matches the filter on Elderly, so links to deleted parents are hidden too
        builder.HasQueryFilter(f => !f.Elderly.IsDeleted);
    }
}