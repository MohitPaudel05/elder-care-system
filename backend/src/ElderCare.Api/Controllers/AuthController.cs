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
        var id = currentUser.UserId ?? throw new UnauthorizedException("Invalid token.");
        return verification.TryRequest(id) ? Accepted() : StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    [HttpPost("verify-email")]
    [Authorize]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request)
    {
        var id = currentUser.UserId ?? throw new UnauthorizedException("Invalid token.");
        await verification.VerifyAsync(id, request);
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
        await authService.LogoutAsync(currentUser.UserId ?? throw new UnauthorizedException("Invalid token."));
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken ct)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedException("Invalid token.");
        return Ok(await authService.GetCurrentUserAsync(userId, ct));
    }
}
