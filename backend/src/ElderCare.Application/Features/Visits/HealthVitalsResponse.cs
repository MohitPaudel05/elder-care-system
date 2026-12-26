namespace ElderCare.Application.Features.Visits;

public record HealthVitalsResponse(
    Guid Id,
    Guid VisitId,
    Guid ElderlyId,
    int? SystolicBp,
    int? DiastolicBp,
    decimal? BloodSugar,
    string? BloodSugarContext,
    int? HeartRate,
    decimal? TemperatureCelsius,
    int? SpO2,
    decimal? WeightKg,
    DateTimeOffset RecordedAt);
