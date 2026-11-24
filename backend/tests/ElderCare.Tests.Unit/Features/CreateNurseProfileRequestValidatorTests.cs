using ElderCare.Application.Features.NurseProfiles;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class CreateNurseProfileRequestValidatorTests
{
    private readonly CreateNurseProfileRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_PassesValidation()
    {
        var request = new CreateNurseProfileRequest(
            LicenseNumber: "NNC-12345",
            Qualification: "B.Sc. Nursing",
            YearsOfExperience: 5,
            Specialization: "Geriatric Care",
            ServiceArea: "Kathmandu Valley",
            Bio: "Experienced in home elder care.");

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyLicenseNumber_FailsValidation(string license)
    {
        var request = new CreateNurseProfileRequest(
            LicenseNumber: license,
            Qualification: "Staff Nurse",
            YearsOfExperience: 3,
            Specialization: null,
            ServiceArea: "Lalitpur",
            Bio: null);

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(request.LicenseNumber));
    }

    [Fact]
    public void NegativeYearsOfExperience_FailsValidation()
    {
        var request = new CreateNurseProfileRequest(
            LicenseNumber: "NNC-999",
            Qualification: "PCL Nursing",
            YearsOfExperience: -1,
            Specialization: null,
            ServiceArea: "Bhaktapur",
            Bio: null);

        var result = _validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(request.YearsOfExperience));
    }
}
