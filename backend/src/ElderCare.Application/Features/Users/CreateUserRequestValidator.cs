using ElderCare.Application.Common.Constants;

using FluentValidation;

namespace ElderCare.Application.Features.Users;

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    private static readonly string[] AllowedRoles = [Roles.Nurse, Roles.Admin];

    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+[1-9]\d{7,14}$")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage("Phone number must be in international format, e.g. +9779812345678.");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.Role).Must(role => AllowedRoles.Contains(role))
            .WithMessage("Role must be Nurse or Admin.");
    }
}