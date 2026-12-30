using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.Auth;

using FluentValidation;

using Microsoft.AspNetCore.Identity;

namespace ElderCare.Infrastructure.Identity;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    JwtTokenService tokenService,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";

    public async Task<bool> IsSessionValidAsync(Guid id, string? role, string? version)
    {
        if (string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(version))
            return false;

        var user = await userManager.FindByIdAsync(id.ToString());
        return user is { IsActive: true, SecurityStamp: not null } &&
            JwtTokenService.SessionVersion(user.SecurityStamp) == version &&
            await userManager.IsInRoleAsync(user, role);
    }

    public async Task LogoutAsync(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString())
            ?? throw new UnauthorizedException("Session expired.");
        var result = await userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            throw new ConflictException("Could not end the session. Please retry.");
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive)
            throw new UnauthorizedException(InvalidCredentials);

        if (await userManager.IsLockedOutAsync(user))
            throw new UnauthorizedException("Account temporarily locked. Please try again later.");

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            throw new UnauthorizedException(InvalidCredentials);
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault()
            ?? throw new ForbiddenException("No role is assigned to this account.");

        var (token, expiresAt) = tokenService.CreateToken(user, role);
        return new AuthResponse(token, expiresAt);
    }

    public async Task<CurrentUserResponse> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
            throw new NotFoundException("User not found.");

        var roles = await userManager.GetRolesAsync(user);
        return new CurrentUserResponse(
            user.Id, user.FullName, user.Email ?? string.Empty, roles.FirstOrDefault() ?? string.Empty,
            user.EmailConfirmed);
    }
}
