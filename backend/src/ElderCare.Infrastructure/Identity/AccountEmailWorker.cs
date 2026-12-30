using System.Threading.Channels;
using ElderCare.Application.Features.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Identity;

internal abstract record AccountEmailRequest;
internal sealed record VerificationEmailRequest(Guid UserId) : AccountEmailRequest;
internal sealed record ResetEmailRequest(string Email) : AccountEmailRequest;

public sealed class AccountEmailQueue(IConfiguration configuration)
{
    public const int LifetimeMinutes = 30;
    private readonly Channel<AccountEmailRequest> _requests = Channel.CreateBounded<AccountEmailRequest>(100);

    internal bool TryEnqueue(AccountEmailRequest request) =>
        bool.TryParse(configuration["Smtp:Enabled"], out var enabled) && enabled &&
        _requests.Writer.TryWrite(request);

    internal IAsyncEnumerable<AccountEmailRequest> ReadAsync(CancellationToken ct) =>
        _requests.Reader.ReadAllAsync(ct);
}

public sealed class AccountEmailWorker(
    AccountEmailQueue requests,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<AccountEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Registration must not prevent immediate password recovery.
        var recent = new Dictionary<(Guid UserId, Type Purpose), DateTimeOffset>();
        await foreach (var request in requests.ReadAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = request switch
                {
                    VerificationEmailRequest verify => await users.FindByIdAsync(verify.UserId.ToString()),
                    ResetEmailRequest reset => await users.FindByEmailAsync(reset.Email),
                    _ => throw new InvalidOperationException("Unknown account email request.")
                };
                if (user is not { IsActive: true, Email: not null }) continue;
                if (request is VerificationEmailRequest && user.EmailConfirmed) continue;

                var now = clock.GetUtcNow();
                foreach (var id in recent.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToArray())
                    recent.Remove(id);
                if (!recent.TryAdd((user.Id, request.GetType()), now.AddMinutes(1))) continue;

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                if (request is VerificationEmailRequest)
                {
                    var token = await users.GenerateEmailConfirmationTokenAsync(user);
                    var mail = scope.ServiceProvider.GetRequiredService<IVerificationEmail>();
                    await mail.SendVerificationAsync(user.Email, token, timeout.Token);
                }
                else
                {
                    var token = await users.GeneratePasswordResetTokenAsync(user);
                    var mail = scope.ServiceProvider.GetRequiredService<IPasswordResetEmail>();
                    await mail.SendResetAsync(user.Email, token, timeout.Token);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception error)
            {
                logger.LogWarning("Account email delivery failed ({Purpose}, {Type}).",
                    request.GetType().Name, error.GetType().Name);
            }
        }
    }
}
