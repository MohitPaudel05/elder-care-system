namespace ElderCare.Application.Features.Visits;

public record HealthVitalsDto(
    int? SystolicBp,
    int? DiastolicBp,
    decimal? BloodSugar,
    string? BloodSugarContext,
    int? HeartRate,
    decimal? TemperatureCelsius,
    int? SpO2,
    decimal? WeightKg);
