using System.ComponentModel.DataAnnotations;

namespace ElderCare.Application.Features.Auth;

public record VerifyEmailRequest([Required, MaxLength(2048)] string Token);

public interface IEmailVerificationService
{
    bool TryRequest(Guid userId);
    Task VerifyAsync(Guid userId, VerifyEmailRequest request);
}

public interface IVerificationEmail
{
    Task SendVerificationAsync(string recipient, string token, CancellationToken ct);
}
