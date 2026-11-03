namespace ElderCare.Application.Features.ElderlyProfiles;

public record UpdateElderlyRequest(
    string? FullName = null,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? Address = null,
    string? BloodGroup = null,
    string? MedicalConditions = null,
    string? Allergies = null,
    string? Medications = null) : IElderlyDetails;
