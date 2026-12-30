using System.Threading.Channels;
using ElderCare.Application.Features.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace ElderCare.Infrastructure.Identity;

public sealed class PasswordResetService(
    UserManager<ApplicationUser> users,
    Channel<string> requests,
    IConfiguration configuration) : IPasswordResetService
{
    public const int LifetimeMinutes = 30;

    // Keep account lookup and SMTP latency out of the anonymous response.
    public bool TryRequest(string email) =>
        bool.TryParse(configuration["Smtp:Enabled"], out var enabled) && enabled &&
        requests.Writer.TryWrite(email.Trim());

    public async Task ResetAsync(ResetPasswordRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is not { IsActive: true })
            throw InvalidReset();

        // Identity rotates the security stamp with the password, revoking tokens and JWTs.
        var result = await users.ResetPasswordAsync(user, request.Token.Trim(), request.NewPassword);
        if (result.Succeeded) return;
        if (result.Errors.Any(error => !error.Code.StartsWith("Password", StringComparison.Ordinal)))
            throw InvalidReset();
        throw result.ToValidationException();
    }

    private static ValidationException InvalidReset() => new("The password reset request is invalid or expired.");
}
