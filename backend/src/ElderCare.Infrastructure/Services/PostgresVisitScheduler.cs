using ElderCare.Application.Interfaces.Services;
using ElderCare.Application.Services;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Services;

// The admin endpoint and all worker instances serialize their read/insert cycle.
// PostgreSQL releases this transaction-scoped lock on commit or rollback.
internal sealed class PostgresVisitScheduler(AppDbContext db, VisitSchedulerService scheduler) : IVisitSchedulerService
{
    public async Task<int> GenerateRecurringVisitsAsync(int weeksAhead = 2, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1464156485, 5)", ct);
        var count = await scheduler.GenerateRecurringVisitsAsync(weeksAhead, ct);
        await transaction.CommitAsync(ct);
        return count;
    }
}
