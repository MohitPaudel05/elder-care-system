using FluentValidation;

namespace ElderCare.Application.Features.EmergencyContacts;

public class CreateEmergencyContactRequestValidator : AbstractValidator<CreateEmergencyContactRequest>
{
    public CreateEmergencyContactRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^\+[1-9]\d{7,14}$")
            .WithMessage("Phone number must be in international format, e.g. +9779812345678.");
        RuleFor(x => x.Relationship).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Priority).InclusiveBetween(1, 2);
    }
}
