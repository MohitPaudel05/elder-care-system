using ElderCare.Domain.Enums;
using FluentValidation;

namespace ElderCare.Application.Features.Visits;

public class HealthVitalsDtoValidator : AbstractValidator<HealthVitalsDto>
{
    public HealthVitalsDtoValidator()
    {
        RuleFor(x => x).Must(v => v.SystolicBp.HasValue || v.DiastolicBp.HasValue ||
            v.BloodSugar.HasValue || v.HeartRate.HasValue || v.TemperatureCelsius.HasValue ||
            v.SpO2.HasValue || v.WeightKg.HasValue)
            .WithMessage("Supply at least one measurement or omit vitals.");

        RuleFor(x => x.SystolicBp)
            .InclusiveBetween(40, 300).WithMessage("Systolic BP must be between 40 and 300 mmHg.")
            .When(x => x.SystolicBp.HasValue);

        RuleFor(x => x.DiastolicBp)
            .InclusiveBetween(30, 200).WithMessage("Diastolic BP must be between 30 and 200 mmHg.")
            .When(x => x.DiastolicBp.HasValue);

        RuleFor(x => x.BloodSugar)
            .InclusiveBetween(20, 1000).WithMessage("Blood sugar must be between 20 and 1000 mg/dL.")
            .When(x => x.BloodSugar.HasValue);

        RuleFor(x => x.BloodSugarContext)
            .IsEnumName(typeof(BloodSugarContext), caseSensitive: false)
            .WithMessage("Blood sugar context must be Fasting, PostPrandial, or Random.")
            .When(x => !string.IsNullOrWhiteSpace(x.BloodSugarContext));

        RuleFor(x => x.HeartRate)
            .InclusiveBetween(30, 250).WithMessage("Heart rate must be between 30 and 250 BPM.")
            .When(x => x.HeartRate.HasValue);

        RuleFor(x => x.TemperatureCelsius)
            .InclusiveBetween(30m, 45m).WithMessage("Body temperature must be between 30°C and 45°C.")
            .When(x => x.TemperatureCelsius.HasValue);

        RuleFor(x => x.SpO2)
            .InclusiveBetween(50, 100).WithMessage("SpO2 must be between 50% and 100%.")
            .When(x => x.SpO2.HasValue);

        RuleFor(x => x.WeightKg)
            .InclusiveBetween(20m, 300m).WithMessage("Weight must be between 20 and 300 kg.")
            .When(x => x.WeightKg.HasValue);
    }
}
