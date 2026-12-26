using FluentValidation;

namespace ElderCare.Application.Features.Visits;

public class CreateAdHocVisitRequestValidator : AbstractValidator<CreateAdHocVisitRequest>
{
    public CreateAdHocVisitRequestValidator()
    {
        RuleFor(x => x.ElderlyId)
            .NotEmpty().WithMessage("Elderly ID is required.");

        RuleFor(x => x.VisitedAt)
            .NotEmpty().WithMessage("Visit timestamp is required.");

        RuleFor(x => x.AttentionDetails)
            .NotEmpty().WithMessage("Attention details must be provided when RequiresAttention is true.")
            .MaximumLength(1000).WithMessage("Attention details must not exceed 1000 characters.")
            .When(x => x.RequiresAttention);

        RuleFor(x => x.GeneralCondition)
            .MaximumLength(500).WithMessage("General condition must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.GeneralCondition));

        RuleFor(x => x.Observations)
            .MaximumLength(2000).WithMessage("Observations must not exceed 2000 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Observations));

        RuleFor(x => x.Vitals!)
            .SetValidator(new HealthVitalsDtoValidator())
            .When(x => x.Vitals != null);
    }
}
