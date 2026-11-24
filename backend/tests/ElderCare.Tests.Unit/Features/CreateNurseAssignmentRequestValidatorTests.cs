using ElderCare.Application.Features.NurseAssignments;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class CreateNurseAssignmentRequestValidatorTests
{
    private readonly CreateNurseAssignmentRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_PassesValidation()
    {
        var request = new CreateNurseAssignmentRequest(
            ElderlyId: Guid.NewGuid(),
            NurseId: Guid.NewGuid(),
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: new DateOnly(2027, 5, 31),
            VisitFrequencyPerWeek: 2,
            RecurringDays: ["Sunday", "Thursday"],
            Notes: "Twice weekly checkups.");

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void EndDateBeforeStartDate_FailsValidation()
    {
        var request = new CreateNurseAssignmentRequest(
            ElderlyId: Guid.NewGuid(),
            NurseId: Guid.NewGuid(),
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: new DateOnly(2026, 11, 1),
            VisitFrequencyPerWeek: 1,
            RecurringDays: ["Sunday"],
            Notes: null);

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(request.EndDate));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void InvalidFrequency_FailsValidation(int frequency)
    {
        var request = new CreateNurseAssignmentRequest(
            ElderlyId: Guid.NewGuid(),
            NurseId: Guid.NewGuid(),
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: null,
            VisitFrequencyPerWeek: frequency,
            RecurringDays: ["Sunday"],
            Notes: null);

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(request.VisitFrequencyPerWeek));
    }

    [Fact]
    public void InvalidDayOfWeek_FailsValidation()
    {
        var request = new CreateNurseAssignmentRequest(
            ElderlyId: Guid.NewGuid(),
            NurseId: Guid.NewGuid(),
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: null,
            VisitFrequencyPerWeek: 1,
            RecurringDays: ["Funday"], // Not a day of week
            Notes: null);

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(request.RecurringDays));
    }
}
