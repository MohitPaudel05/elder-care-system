using ElderCare.Domain.Common;

namespace ElderCare.Domain.Entities;

public class EmergencyContact : BaseEntity
{
    public const int MaxPerParent = 2;

    public Guid ElderlyId { get; set; }
    public Elderly Elderly { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Relationship { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int Priority { get; set; } = 1;
}
