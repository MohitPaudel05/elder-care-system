using ElderCare.Domain.Common;

namespace ElderCare.Domain.Entities;

public class FamilyElderly : BaseEntity
{
    public Guid ElderlyId { get; set; }
    public Elderly Elderly { get; set; } = null!;

    // The family user. Domain cannot reference ApplicationUser (it lives in
    // Infrastructure), so the foreign key to users is set up in the EF configuration.
    public Guid UserId { get; set; }

    public string Relation { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}