using ElderCare.Application.Common.Constants;
using ElderCare.Application.Interfaces.External;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Services;

public sealed class NotificationProcessor(AppDbContext db, IEmailNotificationService mail, TimeProvider clock)
{
    private IQueryable<Guid> ActiveAdmins =>
        from user in db.Users
        join membership in db.UserRoles on user.Id equals membership.UserId
        join role in db.Roles on membership.RoleId equals role.Id
        where user.IsActive && role.Name == Roles.Admin
        select user.Id;

    // A committed visit doubles as the durable source of the event. Queue rows and
    // the processed marker commit together, independently of the clinical write.
    public async Task QueueAsync(CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1464156485, 10)", ct);
        var visits = await db.Visits.Where(v => !v.AlertsQueued && (v.Status == VisitStatus.Missed ||
            (v.Status == VisitStatus.Completed && v.RequiresAttention)))
            .OrderBy(v => v.CreatedAt).ThenBy(v => v.Id).Take(100).ToListAsync(ct);
        if (visits.Count == 0) return;

        var parents = visits.Select(v => v.ElderlyId).Distinct().ToArray();
        var links = await (from link in db.FamilyElderlyLinks
                           join user in db.Users on link.UserId equals user.Id
                           where parents.Contains(link.ElderlyId) && user.IsActive
                           select new { link.ElderlyId, link.UserId }).ToListAsync(ct);
        var family = links.ToLookup(l => l.ElderlyId, l => l.UserId);
        var admins = await ActiveAdmins.ToListAsync(ct);
        var now = clock.GetUtcNow();
        foreach (var visit in visits)
        {
            var missed = visit.Status == VisitStatus.Missed;
            var users = family[visit.ElderlyId].ToHashSet();
            if (missed) users.UnionWith(admins);
            foreach (var user in users)
            {
                var type = missed ? "Missed" : "Flagged";
                db.Notifications.Add(new Notification
                {
                    UserId = user, VisitId = visit.Id, EventType = type, Channel = "InApp",
                    Status = "Delivered", SentAt = now
                });
                db.Notifications.Add(new Notification
                {
                    UserId = user, VisitId = visit.Id, EventType = type, Channel = "Email"
                });
            }
            visit.AlertsQueued = true;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<bool> DeliverNextAsync(CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1464156485, 11)", ct);
        var now = clock.GetUtcNow();
        var row = await db.Notifications.Where(n => n.Channel == "Email" && n.Status == "Pending" &&
            (n.NextAttemptAt == null || n.NextAttemptAt <= now))
            .OrderBy(n => n.CreatedAt).ThenBy(n => n.Id).FirstOrDefaultAsync(ct);
        if (row == null) return false;

        var permitted = await db.FamilyElderlyLinks.AnyAsync(l => l.UserId == row.UserId &&
                l.Elderly.Visits.Any(v => v.Id == row.VisitId), ct) ||
            (row.EventType == "Missed" && await ActiveAdmins.ContainsAsync(row.UserId, ct));
        var email = await db.Users.Where(u => u.Id == row.UserId && u.IsActive && u.EmailConfirmed)
            .Select(u => u.Email).SingleOrDefaultAsync(ct);
        if (!permitted || string.IsNullOrWhiteSpace(email))
            row.Status = "Suppressed";
        else
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                await mail.SendAsync(email, row.Id, timeout.Token);
                row.Status = "Sent";
                row.SentAt = clock.GetUtcNow();
                row.NextAttemptAt = null;
                row.Attempts++;
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                // SMTP exceptions can include recipient information.
                row.RecordFailure(clock.GetUtcNow());
            }
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
