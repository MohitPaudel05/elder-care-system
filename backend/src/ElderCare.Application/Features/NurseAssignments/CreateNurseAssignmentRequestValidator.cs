using FluentValidation;

namespace ElderCare.Application.Features.NurseAssignments;

public class CreateNurseAssignmentRequestValidator : AbstractValidator<CreateNurseAssignmentRequest>
{
    private static readonly HashSet<string> ValidDays = Enum.GetNames<DayOfWeek>()
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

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
            .InclusiveBetween(1, 7)
            .WithMessage("Visit frequency must be between 1 and 7 days per week.");

        RuleFor(x => x.RecurringDays)
            .NotEmpty().WithMessage("At least one recurring visit day must be specified.")
            .Must(days => days != null && days.Count > 0 && days.All(d => ValidDays.Contains(d.Trim())))
            .WithMessage("Recurring days must contain valid weekday names (e.g. Sunday, Thursday).");

        RuleFor(x => x.Notes)
            .MaximumLength(500).WithMessage("Notes must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}
