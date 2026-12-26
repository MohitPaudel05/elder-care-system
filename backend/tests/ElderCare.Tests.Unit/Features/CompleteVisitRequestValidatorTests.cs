using ElderCare.Application.Features.Visits;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class CompleteVisitRequestValidatorTests
{
    private readonly CompleteVisitRequestValidator _validator = new();

    [Fact]
    public void WhenRequiresAttentionTrue_AndAttentionDetailsMissing_FailsValidation()
    {
        var request = new CompleteVisitRequest(
            VisitedAt: DateTimeOffset.UtcNow,
            GeneralCondition: "Fatigued",
            Observations: "High blood pressure observed",
            RequiresAttention: true,
            AttentionDetails: null,
            Vitals: null);

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(request.AttentionDetails));
    }

    [Fact]
    public void WhenRequiresAttentionTrue_AndAttentionDetailsProvided_PassesValidation()
    {
        var request = new CompleteVisitRequest(
            VisitedAt: DateTimeOffset.UtcNow,
            GeneralCondition: "Weak",
            Observations: "Patient complained of chest discomfort",
            RequiresAttention: true,
            AttentionDetails: "Recommend urgent consultation with cardiologist",
            Vitals: new HealthVitalsDto(150, 95, 180, "PostPrandial", 95, 37.1m, 96, 68));

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeTrue();
    }
}
