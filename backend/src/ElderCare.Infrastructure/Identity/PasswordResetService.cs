using ElderCare.Application.Features.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Identity;

namespace ElderCare.Infrastructure.Identity;

public sealed class PasswordResetService(
    UserManager<ApplicationUser> users,
    AccountEmailQueue queue) : IPasswordResetService
{
    // Keep account lookup and SMTP latency out of the anonymous response.
    public bool TryRequest(string email) => queue.TryEnqueue(new ResetEmailRequest(email.Trim()));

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
