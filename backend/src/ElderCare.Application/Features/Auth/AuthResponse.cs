namespace ElderCare.Application.Features.Auth;

public record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt);