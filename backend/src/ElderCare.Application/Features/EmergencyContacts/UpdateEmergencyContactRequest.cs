namespace ElderCare.Application.Features.EmergencyContacts;

public record UpdateEmergencyContactRequest(
    string? Name = null,
    string? PhoneNumber = null,
    string? Relationship = null,
    bool? IsPrimary = null,
    int? Priority = null);
