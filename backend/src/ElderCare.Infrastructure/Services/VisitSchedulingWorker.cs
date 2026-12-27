using ElderCare.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Services;

public sealed record VisitSchedulingOptions(bool Enabled, TimeZoneInfo TimeZone, TimeSpan Interval, int WeeksAhead)
{
    public static VisitSchedulingOptions Load(IConfiguration configuration)
    {
        var section = configuration.GetSection("VisitScheduling");
        if (!bool.TryParse(section["Enabled"] ?? "true", out var enabled) ||
            !int.TryParse(section["IntervalMinutes"] ?? "15", out var minutes) || minutes is < 1 or > 1440 ||
            !int.TryParse(section["WeeksAhead"] ?? "2", out var weeks) || weeks is < 1 or > 8)
            throw new InvalidOperationException("Invalid VisitScheduling settings. Use a boolean Enabled, 1-1440 minutes and 1-8 weeks.");

        var zone = TimeZoneInfo.FindSystemTimeZoneById(section["TimeZone"] ?? "Asia/Kathmandu");
        return new(enabled, zone, TimeSpan.FromMinutes(minutes), weeks);
    }
}

internal sealed class CareTimeProvider(TimeZoneInfo zone) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => zone;
}

public sealed class VisitSchedulingWorker(
    IServiceScopeFactory scopes,
    VisitSchedulingOptions options,
    TimeProvider clock,
    ILogger<VisitSchedulingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var scheduler = scope.ServiceProvider.GetRequiredService<IVisitSchedulerService>();
                var count = await scheduler.GenerateRecurringVisitsAsync(options.WeeksAhead, stoppingToken);
                logger.LogInformation("Scheduled {Count} new visits.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                logger.LogError("Visit scheduling failed ({ErrorType}). Retrying next interval.", error.GetType().Name);
            }

            await Task.Delay(options.Interval, clock, stoppingToken);
        }
    }
}
