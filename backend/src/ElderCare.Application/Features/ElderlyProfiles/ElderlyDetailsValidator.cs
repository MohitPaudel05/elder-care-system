using ElderCare.Domain.Enums;

using FluentValidation;

namespace ElderCare.Application.Features.ElderlyProfiles;

public abstract class ElderlyDetailsValidator<T> : AbstractValidator<T> where T : IElderlyDetails
{
    private static readonly string[] BloodGroups = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

    protected ElderlyDetailsValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);

        RuleFor(x => x.DateOfBirth)
            .Must(d => d <= Today(timeProvider)).WithMessage("Date of birth cannot be in the future.")
            .Must(d => d >= Today(timeProvider).AddYears(-120)).WithMessage("Date of birth is not realistic.");

        RuleFor(x => x.Gender)
            .Must(g => Enum.GetNames<Gender>().Contains(g, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Gender must be Male, Female or Other.");

        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);

        RuleFor(x => x.BloodGroup)
            .Must(b => BloodGroups.Contains(b!.Trim(), StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.BloodGroup))
            .WithMessage("Blood group must be one of A+, A-, B+, B-, AB+, AB-, O+, O-.");

        RuleFor(x => x.MedicalConditions).MaximumLength(2000);
        RuleFor(x => x.Allergies).MaximumLength(1000);
        RuleFor(x => x.Medications).MaximumLength(2000);
    }

    private static DateOnly Today(TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
}