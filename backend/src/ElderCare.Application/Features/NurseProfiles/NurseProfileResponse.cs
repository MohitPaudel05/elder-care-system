namespace ElderCare.Application.Features.NurseProfiles;

public record NurseProfileResponse(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string LicenseNumber,
    string Qualification,
    int YearsOfExperience,
    string? Specialization,
    string ServiceArea,
    bool IsAvailable,
    string? Bio,
    DateTimeOffset CreatedAt);
