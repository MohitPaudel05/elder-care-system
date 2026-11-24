namespace ElderCare.Application.Features.NurseAssignments;

public record CreateNurseAssignmentRequest(
    Guid ElderlyId,
    Guid NurseId,
    DateOnly StartDate,
    DateOnly? EndDate,
    int VisitFrequencyPerWeek,
    List<string> RecurringDays,
    string? Notes);
