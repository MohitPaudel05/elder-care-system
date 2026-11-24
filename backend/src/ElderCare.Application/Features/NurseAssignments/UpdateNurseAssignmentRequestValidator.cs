using FluentValidation;

namespace ElderCare.Application.Features.NurseAssignments;

public class UpdateNurseAssignmentRequestValidator : AbstractValidator<UpdateNurseAssignmentRequest>
{
    private static readonly HashSet<string> ValidDays = Enum.GetNames<DayOfWeek>()
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public UpdateNurseAssignmentRequestValidator()
    {
        RuleFor(x => x.VisitFrequencyPerWeek)
            .InclusiveBetween(1, 7)
            .WithMessage("Visit frequency must be between 1 and 7 days per week.")
            .When(x => x.VisitFrequencyPerWeek.HasValue);

        RuleFor(x => x.RecurringDays)
            .Must(days => days == null || (days.Count > 0 && days.All(d => ValidDays.Contains(d.Trim()))))
            .WithMessage("Recurring days must contain valid weekday names (e.g. Sunday, Thursday).")
            .When(x => x.RecurringDays != null);

        RuleFor(x => x.Notes)
            .MaximumLength(500).WithMessage("Notes must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}
