namespace ElderCare.Application.Features.Auth;

public record CurrentUserResponse(
    Guid Id, string FullName, string Email, string Role, bool EmailConfirmed, string? PhoneNumber);
