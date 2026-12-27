using FluentValidation;

namespace ElderCare.Application.Features.NurseAssignments;

public class UpdateNurseAssignmentRequestValidator : AbstractValidator<UpdateNurseAssignmentRequest>
{
    public UpdateNurseAssignmentRequestValidator()
    {
        RuleFor(x => x.VisitFrequencyPerWeek)
            .InclusiveBetween(1, 2)
            .WithMessage("Visit frequency must be one or two visits per week.")
            .When(x => x.VisitFrequencyPerWeek.HasValue);

        RuleFor(x => x.RecurringDays)
            .Must((request, days) => WeeklySchedule.IsValid(request.VisitFrequencyPerWeek, days))
            .WithMessage(WeeklySchedule.Message)
            .When(x => x.RecurringDays != null);

        RuleFor(x => x.Notes)
            .MaximumLength(500).WithMessage("Notes must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}
