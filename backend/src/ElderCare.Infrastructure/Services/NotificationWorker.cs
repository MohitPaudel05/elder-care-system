using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Services;

public class NotificationWorker(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<NotificationProcessor>();
                await processor.QueueAsync(ct);
                if (bool.TryParse(config["Smtp:Enabled"], out var enabled) && enabled)
                {
                    for (var i = 0; i < 20; i++)
                        if (!await processor.DeliverNextAsync(ct)) break;
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception error)
            {
                logger.LogError("Notification processing failed ({Type}). Retrying next interval.", error.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
        }
    }
}
