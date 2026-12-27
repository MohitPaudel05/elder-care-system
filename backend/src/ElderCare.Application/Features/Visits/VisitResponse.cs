namespace ElderCare.Application.Features.Visits;

public record VisitResponse(
    Guid Id,
    Guid ElderlyId,
    string ElderlyName,
    Guid NurseId,
    string NurseName,
    Guid? AssignmentId,
    DateOnly ScheduledDate,
    DateTimeOffset? VisitedAt,
    string Status,
    string? GeneralCondition,
    string? Observations,
    bool RequiresAttention,
    string? AttentionDetails,
    HealthVitalsResponse? Vitals,
    DateTimeOffset CreatedAt);
