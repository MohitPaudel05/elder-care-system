using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.Auth;
using ElderCare.Application.Interfaces.External;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using FluentValidation;

namespace ElderCare.Application.Services;

public class RegistrationService(
    IUserRepository users,
    IIdentityService identity,
    ITokenService tokens,
    IEmailVerificationService verification,
    IValidator<RegisterRequest> validator) : IRegistrationService
{
    public async Task<AuthResponse> RegisterFamilyAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim();
        if (await users.EmailExistsAsync(email, ct))
            throw new ConflictException("An account with this email already exists.");

        var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        if (phone is not null && await users.PhoneExistsAsync(phone, ct))
            throw new ConflictException("An account with this phone number already exists.");

        // The role is fixed here, never taken from the request
        var account = await identity.CreateUserAsync(
            new NewUser(request.FullName.Trim(), email, phone, request.Password, Roles.Family, EmailConfirmed: false),
            ct);

        // Registration is committed. If mail is unavailable, the user can request a resend.
        verification.TryRequest(account.Id);
        return tokens.CreateToken(account);
    }
}
