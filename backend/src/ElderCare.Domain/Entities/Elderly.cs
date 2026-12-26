using ElderCare.Domain.Common;
using ElderCare.Domain.Enums;

namespace ElderCare.Domain.Entities;

public class Elderly : BaseEntity, ISoftDeletable
{
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    public string? MedicalConditions { get; set; }
    public string? Allergies { get; set; }
    public string? Medications { get; set; }

    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public List<FamilyElderly> Links { get; } = [];
    public List<EmergencyContact> EmergencyContacts { get; } = [];
    public List<NurseAssignment> NurseAssignments { get; } = [];
    public List<Visit> Visits { get; } = [];

    public void SoftDelete(DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedAt = now;
    }
}