using ElderCare.Application.Features.EmergencyContacts;

namespace ElderCare.Application.Features.NurseAssignments;

public record NurseParentResponse(
    Guid ElderlyId, string FullName, DateOnly DateOfBirth, string Address, string? BloodGroup,
    string? MedicalConditions, string? Allergies, string? Medications, Guid AssignmentId,
    DateOnly StartDate, DateOnly? EndDate, string[] RecurringDays, string? Notes,
    List<EmergencyContactResponse> EmergencyContacts);
