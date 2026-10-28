namespace ElderCare.Application.Features.Users;

public record UserResponse(
    Guid Id, string FullName, string Email, string? PhoneNumber,
    string Role, bool IsActive, DateTimeOffset CreatedAt);