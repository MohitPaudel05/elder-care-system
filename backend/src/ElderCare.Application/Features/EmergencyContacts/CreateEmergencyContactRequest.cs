namespace ElderCare.Application.Features.EmergencyContacts;

public record CreateEmergencyContactRequest(
    string Name,
    string PhoneNumber,
    string Relationship,
    bool IsPrimary = false,
    int Priority = 1);
