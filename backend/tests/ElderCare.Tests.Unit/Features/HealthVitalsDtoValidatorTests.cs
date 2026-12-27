using ElderCare.Application.Features.Visits;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class HealthVitalsDtoValidatorTests
{
    private readonly HealthVitalsDtoValidator _validator = new();

    [Fact]
    public void ValidVitals_PassesValidation()
    {
        var vitals = new HealthVitalsDto(
            SystolicBp: 120,
            DiastolicBp: 80,
            BloodSugar: 105.5m,
            BloodSugarContext: "Fasting",
            HeartRate: 72,
            TemperatureCelsius: 36.6m,
            SpO2: 98,
            WeightKg: 65.5m);

        var result = _validator.Validate(vitals);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void OutOfRangeSystolicBp_FailsValidation()
    {
        var vitals = new HealthVitalsDto(
            SystolicBp: 450,
            DiastolicBp: 80,
            BloodSugar: 100,
            BloodSugarContext: "Random",
            HeartRate: 75,
            TemperatureCelsius: 37.0m,
            SpO2: 99,
            WeightKg: 60);

        var result = _validator.Validate(vitals);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(vitals.SystolicBp));
    }

    [Fact]
    public void InvalidBloodSugarContext_FailsValidation()
    {
        var vitals = new HealthVitalsDto(
            SystolicBp: 120,
            DiastolicBp: 80,
            BloodSugar: 110,
            BloodSugarContext: "InvalidContext",
            HeartRate: 72,
            TemperatureCelsius: 36.8m,
            SpO2: 97,
            WeightKg: 68);

        var result = _validator.Validate(vitals);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(vitals.BloodSugarContext));
    }

    [Fact]
    public void OutOfRangeTemperature_FailsValidation()
    {
        var vitals = new HealthVitalsDto(
            SystolicBp: 120,
            DiastolicBp: 80,
            BloodSugar: 90,
            BloodSugarContext: "Fasting",
            HeartRate: 80,
            TemperatureCelsius: 48.5m,
            SpO2: 98,
            WeightKg: 70);

        var result = _validator.Validate(vitals);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(vitals.TemperatureCelsius));
    }

    [Fact]
    public void OutOfRangeSpO2_FailsValidation()
    {
        var vitals = new HealthVitalsDto(
            SystolicBp: 120,
            DiastolicBp: 80,
            BloodSugar: 95,
            BloodSugarContext: "Fasting",
            HeartRate: 70,
            TemperatureCelsius: 36.5m,
            SpO2: 105,
            WeightKg: 65);

        var result = _validator.Validate(vitals);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(vitals.SpO2));
    }
}
