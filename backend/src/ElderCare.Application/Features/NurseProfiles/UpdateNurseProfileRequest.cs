namespace ElderCare.Application.Features.NurseProfiles;

public record UpdateNurseProfileRequest(
    string? LicenseNumber,
    string? Qualification,
    int? YearsOfExperience,
    string? Specialization,
    string? ServiceArea,
    bool? IsAvailable,
    string? Bio);
