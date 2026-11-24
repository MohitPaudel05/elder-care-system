namespace ElderCare.Application.Features.NurseAssignments;

public record NurseAssignmentResponse(
    Guid Id,
    Guid ElderlyId,
    string ElderlyName,
    Guid NurseId,
    string NurseName,
    string? NursePhoneNumber,
    DateOnly StartDate,
    DateOnly? EndDate,
    int VisitFrequencyPerWeek,
    List<string> RecurringDays,
    string? Notes,
    bool IsActive,
    DateTimeOffset CreatedAt);
