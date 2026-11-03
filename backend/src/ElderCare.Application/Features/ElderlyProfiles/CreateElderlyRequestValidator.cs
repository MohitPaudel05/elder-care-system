using FluentValidation;

namespace ElderCare.Application.Features.ElderlyProfiles;

public class CreateElderlyRequestValidator : ElderlyDetailsValidator<CreateElderlyRequest>
{
    public CreateElderlyRequestValidator(TimeProvider timeProvider) : base(timeProvider)
    {
        RuleFor(x => x.Relation).NotEmpty().MaximumLength(50);
    }
}