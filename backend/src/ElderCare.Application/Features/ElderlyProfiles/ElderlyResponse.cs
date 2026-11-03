namespace ElderCare.Application.Features.ElderlyProfiles;

public record ElderlyResponse(
    Guid Id,
    string FullName,
    DateOnly DateOfBirth,
    string Gender,
    string Address,
    string? BloodGroup,
    string? MedicalConditions,
    string? Allergies,
    string? Medications,
    string? Relation,
    bool IsPrimary,
    DateTimeOffset CreatedAt);