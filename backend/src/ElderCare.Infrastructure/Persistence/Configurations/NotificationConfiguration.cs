using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElderCare.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Visit).WithMany().HasForeignKey(n => n.VisitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(n => !n.Visit.Elderly.IsDeleted);
        builder.HasIndex(n => new { n.VisitId, n.UserId, n.EventType, n.Channel }).IsUnique();
        builder.HasIndex(n => new { n.UserId, n.Channel, n.CreatedAt });
        builder.HasIndex(n => new { n.Status, n.NextAttemptAt });
    }
}
