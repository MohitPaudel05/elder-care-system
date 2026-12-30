using System.ComponentModel.DataAnnotations;

namespace ElderCare.Application.Features.Auth;

public record ForgotPasswordRequest([Required, EmailAddress, MaxLength(256)] string Email);

public record ResetPasswordRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(2048)] string Token,
    [Required, StringLength(128, MinimumLength = 8)] string NewPassword);

public interface IPasswordResetService
{
    bool TryRequest(string email);
    Task ResetAsync(ResetPasswordRequest request);
}

public interface IPasswordResetEmail
{
    Task SendResetAsync(string recipient, string token, CancellationToken ct);
}
