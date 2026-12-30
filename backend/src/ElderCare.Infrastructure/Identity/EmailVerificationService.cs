using ElderCare.Application.Features.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Identity;

namespace ElderCare.Infrastructure.Identity;

public sealed class EmailVerificationService(
    UserManager<ApplicationUser> users,
    AccountEmailQueue queue) : IEmailVerificationService
{
    public bool TryRequest(Guid userId) => queue.TryEnqueue(new VerificationEmailRequest(userId));

    public async Task VerifyAsync(Guid userId, VerifyEmailRequest request)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is not { IsActive: true, EmailConfirmed: false, Email: not null } ||
            !(await users.ConfirmEmailAsync(user, request.Token.Trim())).Succeeded)
            throw new ValidationException("The verification token is invalid, expired or already used.");
    }
}
