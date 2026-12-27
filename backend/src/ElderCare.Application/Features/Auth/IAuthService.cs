namespace ElderCare.Application.Features.Auth;

public interface IAuthService
{
    Task<bool> IsSessionValidAsync(Guid id, string? role, string? version);
    Task LogoutAsync(Guid id);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<CurrentUserResponse> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}