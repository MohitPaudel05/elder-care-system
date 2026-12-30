using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.Auth;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ElderCare.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(
    IAuthService authService,
    IPasswordResetService passwordReset,
    IEmailVerificationService verification,
    IRegistrationService registration,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
        => Ok(await authService.LoginAsync(request, ct));

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await registration.RegisterFamilyAsync(request, ct));

    [HttpPost("resend-verification-email")]
    [Authorize]
    [EnableRateLimiting("auth")]
    public IActionResult ResendVerificationEmail()
    {
        return verification.TryRequest(UserId) ? Accepted() : StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    [HttpPost("verify-email")]
    [Authorize]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request)
    {
        await verification.VerifyAsync(UserId, request);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public IActionResult ForgotPassword(ForgotPasswordRequest request)
    {
        if (!passwordReset.TryRequest(request.Email))
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        return Accepted(new { message = "If the account is eligible, a password reset email will be sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        await passwordReset.ResetAsync(request);
        return NoContent();
    }

    /// <summary>Sign out this account on all devices.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await authService.LogoutAsync(UserId);
        return NoContent();
    }

    /// <summary>Change the password and sign out all sessions, including this one.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        await authService.ChangePasswordAsync(UserId, request);
        return NoContent();
    }

    /// <summary>Update the signed-in user's name or phone. Send null to clear the phone.</summary>
    [HttpPatch("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> UpdateProfile(UpdateProfileRequest request, CancellationToken ct)
        => Ok(await authService.UpdateProfileAsync(UserId, request, ct));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken ct)
        => Ok(await authService.GetCurrentUserAsync(UserId, ct));

    private Guid UserId => currentUser.UserId ?? throw new UnauthorizedException("Invalid token.");
}
