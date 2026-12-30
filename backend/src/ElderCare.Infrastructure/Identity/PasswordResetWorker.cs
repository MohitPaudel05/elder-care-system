using System.Threading.Channels;
using ElderCare.Application.Features.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Identity;

public sealed class PasswordResetWorker(
    Channel<string> requests,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<PasswordResetWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var recent = new Dictionary<Guid, DateTimeOffset>();
        await foreach (var email in requests.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await users.FindByEmailAsync(email);
                if (user is not { IsActive: true, Email: not null }) continue;

                var now = clock.GetUtcNow();
                foreach (var id in recent.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToArray())
                    recent.Remove(id);
                if (!recent.TryAdd(user.Id, now.AddMinutes(1))) continue;

                var token = await users.GeneratePasswordResetTokenAsync(user);
                var mail = scope.ServiceProvider.GetRequiredService<IPasswordResetEmail>();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                await mail.SendResetAsync(user.Email, token, timeout.Token);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception error)
            {
                logger.LogWarning("Password reset delivery failed ({Type}).", error.GetType().Name);
            }
        }
    }
}
