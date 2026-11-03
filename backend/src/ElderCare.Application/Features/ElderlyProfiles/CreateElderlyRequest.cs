namespace ElderCare.Application.Features.ElderlyProfiles;

public record CreateElderlyRequest(
    string FullName,
    DateOnly DateOfBirth,
    string Gender,
    string Address,
    string? BloodGroup,
    string? MedicalConditions,
    string? Allergies,
    string? Medications,
    string Relation) : IElderlyDetails
{
    string? IElderlyDetails.FullName => FullName;
    DateOnly? IElderlyDetails.DateOfBirth => DateOfBirth;
    string? IElderlyDetails.Gender => Gender;
    string? IElderlyDetails.Address => Address;
}
