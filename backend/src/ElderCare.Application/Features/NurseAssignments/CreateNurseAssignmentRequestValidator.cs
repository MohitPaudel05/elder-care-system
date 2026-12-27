using FluentValidation;

namespace ElderCare.Application.Features.NurseAssignments;

public class CreateNurseAssignmentRequestValidator : AbstractValidator<CreateNurseAssignmentRequest>
{
    public CreateNurseAssignmentRequestValidator()
    {
        RuleFor(x => x.ElderlyId)
            .NotEmpty().WithMessage("Elderly ID is required.");

        RuleFor(x => x.NurseId)
            .NotEmpty().WithMessage("Nurse ID is required.");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required.");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("End date must be greater than or equal to start date.")
            .When(x => x.EndDate.HasValue);

        RuleFor(x => x.VisitFrequencyPerWeek)
            .InclusiveBetween(1, 2)
            .WithMessage("Visit frequency must be one or two visits per week.");

        RuleFor(x => x.RecurringDays)
            .Must((request, days) => WeeklySchedule.IsValid(request.VisitFrequencyPerWeek, days))
            .WithMessage(WeeklySchedule.Message);

        RuleFor(x => x.Notes)
            .MaximumLength(500).WithMessage("Notes must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}
