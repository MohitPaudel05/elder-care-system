namespace ElderCare.Application.Features.EmergencyContacts;

public record EmergencyContactResponse(
    Guid Id,
    Guid ElderlyId,
    string Name,
    string PhoneNumber,
    string Relationship,
    bool IsPrimary,
    int Priority,
    DateTimeOffset CreatedAt);
