using System.Text.Json.Serialization;

namespace ElderCare.Application.Features.NurseProfiles;

public record NurseProfileResponse(
    Guid Id,
    Guid UserId,
    string FullName,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Email,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PhoneNumber,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? LicenseNumber,
    string Qualification,
    int YearsOfExperience,
    string? Specialization,
    string ServiceArea,
    bool IsAvailable,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Bio,
    DateTimeOffset CreatedAt);
