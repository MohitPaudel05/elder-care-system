namespace ElderCare.Application.Features.NurseAssignments;

public record UpdateNurseAssignmentRequest(
    DateOnly? EndDate,
    int? VisitFrequencyPerWeek,
    List<string>? RecurringDays,
    string? Notes,
    bool? IsActive);
