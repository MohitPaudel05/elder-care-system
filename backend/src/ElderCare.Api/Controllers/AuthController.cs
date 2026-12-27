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