using ElderCare.Domain.Common;

namespace ElderCare.Domain.Entities;

public class NurseProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    public string? Specialization { get; set; }
    public string ServiceArea { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;
    public string? Bio { get; set; }
}
