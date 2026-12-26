namespace ElderCare.Application.Features.Visits;

public record CompleteVisitRequest(
    DateTimeOffset? VisitedAt,
    string? GeneralCondition,
    string? Observations,
    bool RequiresAttention,
    string? AttentionDetails,
    HealthVitalsDto? Vitals);
