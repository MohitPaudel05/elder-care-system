namespace ElderCare.Application.Features.NurseProfiles;

public record CreateNurseProfileRequest(
    string LicenseNumber,
    string Qualification,
    int YearsOfExperience,
    string? Specialization,
    string ServiceArea,
    string? Bio);
