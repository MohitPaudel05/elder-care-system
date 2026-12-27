namespace ElderCare.Application.Features.Visits;

public record CreateAdHocVisitRequest(
    Guid ElderlyId,
    DateTimeOffset VisitedAt,
    string? GeneralCondition,
    string? Observations,
    bool RequiresAttention,
    string? AttentionDetails,
    HealthVitalsDto? Vitals);
