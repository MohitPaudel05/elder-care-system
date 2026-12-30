using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ElderCare.Application.Features.Auth;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ChangePasswordRequest(
    [Required, MaxLength(128)] string CurrentPassword,
    [Required, StringLength(128, MinimumLength = 8)] string NewPassword);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateProfileRequest : IValidatableObject
{
    [MaxLength(100)]
    public string? FullName { get; init; }

    // Omitting the field keeps the current number. An explicit null removes it.
    [JsonIgnore]
    public bool HasPhoneNumber { get; private set; }

    [RegularExpression(@"^\+[1-9][0-9]{7,14}$", ErrorMessage = "Use international phone format.")]
    public string? PhoneNumber
    {
        get;
        init
        {
            HasPhoneNumber = true;
            field = value;
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FullName is null && !HasPhoneNumber)
            yield return new ValidationResult("Supply a full name or phone number.");
        if (FullName is not null && string.IsNullOrWhiteSpace(FullName))
            yield return new ValidationResult("Full name cannot be blank.", [nameof(FullName)]);
        if (PhoneNumber is "")
            yield return new ValidationResult("Use null to remove a phone number.", [nameof(PhoneNumber)]);
    }
}
