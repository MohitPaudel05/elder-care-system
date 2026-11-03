namespace ElderCare.Application.Features.Auth;

public record RegisterRequest(string FullName, string Email, string? PhoneNumber, string Password);