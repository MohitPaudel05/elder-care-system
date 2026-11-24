using FluentValidation;

namespace ElderCare.Application.Features.NurseProfiles;

public class CreateNurseProfileRequestValidator : AbstractValidator<CreateNurseProfileRequest>
{
    public CreateNurseProfileRequestValidator()
    {
        RuleFor(x => x.LicenseNumber)
            .NotEmpty().WithMessage("License number is required.")
            .MaximumLength(50).WithMessage("License number must not exceed 50 characters.");

        RuleFor(x => x.Qualification)
            .NotEmpty().WithMessage("Qualification is required.")
            .MaximumLength(100).WithMessage("Qualification must not exceed 100 characters.");

        RuleFor(x => x.YearsOfExperience)
            .GreaterThanOrEqualTo(0).WithMessage("Years of experience cannot be negative.")
            .LessThanOrEqualTo(60).WithMessage("Years of experience is out of valid range.");

        RuleFor(x => x.ServiceArea)
            .NotEmpty().WithMessage("Service area is required.")
            .MaximumLength(200).WithMessage("Service area must not exceed 200 characters.");

        RuleFor(x => x.Specialization)
            .MaximumLength(100).WithMessage("Specialization must not exceed 100 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Specialization));

        RuleFor(x => x.Bio)
            .MaximumLength(500).WithMessage("Bio must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Bio));
    }
}
