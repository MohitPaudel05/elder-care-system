namespace ElderCare.Application.Features.ElderlyProfiles;

// The fields shared by the create and update requests, so they share one set of rules
public interface IElderlyDetails
{
    string? FullName { get; }
    DateOnly? DateOfBirth { get; }
    string? Gender { get; }
    string? Address { get; }
    string? BloodGroup { get; }
    string? MedicalConditions { get; }
    string? Allergies { get; }
    string? Medications { get; }
}
