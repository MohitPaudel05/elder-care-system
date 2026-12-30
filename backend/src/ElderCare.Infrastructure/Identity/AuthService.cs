using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.Auth;
using ElderCare.Application.Interfaces.Repositories;

using FluentValidation;

using Microsoft.AspNetCore.Identity;

namespace ElderCare.Infrastructure.Identity;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    JwtTokenService tokenService,
    IUserRepository accounts,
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

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await ActiveUserAsync(userId);
        if (await userManager.IsLockedOutAsync(user))
            throw new ForbiddenException("Account temporarily locked. Please try again later.");
        if (request.CurrentPassword == request.NewPassword)
            throw new ValidationException("Choose a different new password.");

        // Identity verifies the current password and rotates the stamp used for JWT validation.
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
                await userManager.AccessFailedAsync(user);
            throw result.ToValidationException();
        }
        await userManager.ResetAccessFailedCountAsync(user);
    }

    public async Task<CurrentUserResponse> UpdateProfileAsync(
        Guid userId, UpdateProfileRequest request, CancellationToken ct)
    {
        var user = await ActiveUserAsync(userId);
        if (request.HasPhoneNumber && user.PhoneNumber != request.PhoneNumber)
        {
            if (request.PhoneNumber is not null && await accounts.PhoneExistsAsync(request.PhoneNumber, ct))
                throw new ConflictException("This phone number is already in use.");
            user.PhoneNumber = request.PhoneNumber;
            user.PhoneNumberConfirmed = false;
        }
        if (request.FullName is not null)
            user.FullName = request.FullName.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new ConflictException("Could not save the profile. Reload it and try again.");
        return await ProfileAsync(user);
    }

    public async Task<CurrentUserResponse> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
        => await ProfileAsync(await ActiveUserAsync(userId));

    private async Task<ApplicationUser> ActiveUserAsync(Guid userId)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
            throw new NotFoundException("User not found.");
        return user;
    }

    private async Task<CurrentUserResponse> ProfileAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new CurrentUserResponse(
            user.Id, user.FullName, user.Email ?? string.Empty, roles.FirstOrDefault() ?? string.Empty,
            user.EmailConfirmed, user.PhoneNumber);
    }
}
