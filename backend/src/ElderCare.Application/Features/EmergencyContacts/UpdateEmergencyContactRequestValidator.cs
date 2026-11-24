using FluentValidation;

namespace ElderCare.Application.Features.EmergencyContacts;

public class UpdateEmergencyContactRequestValidator : AbstractValidator<UpdateEmergencyContactRequest>
{
    public UpdateEmergencyContactRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().MaximumLength(100)
            .When(x => x.Name != null);

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+[1-9]\d{7,14}$")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage("Phone number must be in international format, e.g. +9779812345678.");

        RuleFor(x => x.Relationship)
            .NotEmpty().MaximumLength(50)
            .When(x => x.Relationship != null);

        RuleFor(x => x.Priority)
            .InclusiveBetween(1, 2)
            .When(x => x.Priority != null);
    }
}
