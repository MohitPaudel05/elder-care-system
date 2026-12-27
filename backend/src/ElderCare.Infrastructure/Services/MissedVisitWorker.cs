using System.Globalization;
using ElderCare.Application.Services;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Services;

public sealed record MissedVisitOptions(bool Enabled, TimeOnly Cutoff, TimeSpan Interval)
{
    public static MissedVisitOptions Load(IConfiguration config)
    {
        var section = config.GetSection("MissedVisits");
        if (!bool.TryParse(section["Enabled"] ?? "true", out var enabled) ||
            !TimeOnly.TryParseExact(section["Cutoff"] ?? "20:00", "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var cutoff) ||
            !int.TryParse(section["IntervalMinutes"] ?? "5", out var minutes) || minutes is < 1 or > 1440)
            throw new InvalidOperationException("Invalid MissedVisits settings. Use HH:mm and 1-1440 minutes.");
        return new(enabled, cutoff, TimeSpan.FromMinutes(minutes));
    }
}

public sealed class MissedVisitDetector(AppDbContext db, TimeProvider clock, MissedVisitOptions options)
{
    public Task<int> DetectAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var due = MissedVisitPolicy.LastDueDay(TimeZoneInfo.ConvertTime(now, clock.LocalTimeZone), options.Cutoff);
        // The status predicate and update run in one statement, including across worker instances.
        return db.Visits.Where(v => v.Status == VisitStatus.Scheduled && v.ScheduledDate <= due &&
                db.NurseAssignments.Any(a => a.Id == v.AssignmentId && a.NurseId == v.NurseId &&
                    a.ElderlyId == v.ElderlyId && a.IsActive && a.StartDate <= v.ScheduledDate &&
                    (a.EndDate == null || a.EndDate >= v.ScheduledDate)) &&
                db.Users.Any(u => u.Id == v.NurseId && u.IsActive))
            .ExecuteUpdateAsync(set => set.SetProperty(v => v.Status, VisitStatus.Missed)
                .SetProperty(v => v.UpdatedAt, (DateTimeOffset?)now), ct);
    }
}

public sealed class MissedVisitWorker(IServiceScopeFactory scopes, MissedVisitOptions options,
    TimeProvider clock, ILogger<MissedVisitWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var count = await scope.ServiceProvider.GetRequiredService<MissedVisitDetector>().DetectAsync(ct);
                if (count > 0) logger.LogInformation("Marked {Count} visits missed.", count);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception e)
            {
                logger.LogError("Missed visit detection failed ({Type}). Retrying next interval.", e.GetType().Name);
            }
            await Task.Delay(options.Interval, clock, ct);
        }
    }
}
