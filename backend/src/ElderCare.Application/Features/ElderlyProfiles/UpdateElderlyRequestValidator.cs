using ElderCare.Domain.Enums;

using FluentValidation;

namespace ElderCare.Application.Features.ElderlyProfiles;

public class UpdateElderlyRequestValidator : AbstractValidator<UpdateElderlyRequest>
{
    private static readonly string[] BloodGroups = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

    public UpdateElderlyRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.FullName)
            .NotEmpty().MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.FullName));

        RuleFor(x => x.DateOfBirth)
            .Must(d => d <= Today(timeProvider)).WithMessage("Date of birth cannot be in the future.")
            .Must(d => d >= Today(timeProvider).AddYears(-120)).WithMessage("Date of birth is not realistic.")
            .When(x => x.DateOfBirth != null);

        RuleFor(x => x.Gender)
            .Must(g => Enum.GetNames<Gender>().Contains(g, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Gender must be Male, Female or Other.")
            .When(x => !string.IsNullOrWhiteSpace(x.Gender));

        RuleFor(x => x.Address)
            .NotEmpty().MaximumLength(300)
            .When(x => !string.IsNullOrWhiteSpace(x.Address));

        RuleFor(x => x.BloodGroup)
            .Must(b => BloodGroups.Contains(b!.Trim(), StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.BloodGroup))
            .WithMessage("Blood group must be one of A+, A-, B+, B-, AB+, AB-, O+, O-.");

        RuleFor(x => x.MedicalConditions).MaximumLength(2000)
            .When(x => !string.IsNullOrWhiteSpace(x.MedicalConditions));

        RuleFor(x => x.Allergies).MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.Allergies));

        RuleFor(x => x.Medications).MaximumLength(2000)
            .When(x => !string.IsNullOrWhiteSpace(x.Medications));
    }

    private static DateOnly Today(TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
}
