using ElderCare.Application.Features.Auth;

namespace ElderCare.Application.Interfaces.Services;

public interface IRegistrationService
{
    Task<AuthResponse> RegisterFamilyAsync(RegisterRequest request, CancellationToken ct = default);
}