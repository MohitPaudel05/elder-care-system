using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Services;

public class AdminReports(AppDbContext db, ICurrentUser user, TimeProvider clock) : IAdminReports
{
    private void Check(DateOnly from, DateOnly to)
    {
        if (user.Role != Roles.Admin) throw new ForbiddenException("Administrator access required.");
        if (from == DateOnly.MinValue || to == DateOnly.MaxValue || from > to)
            throw new FluentValidation.ValidationException("Supply a valid inclusive date range.");
    }

    private IQueryable<Visit> Window(DateOnly from, DateOnly to, Guid? nurseId)
    {
        Check(from, to);
        return db.Visits.Where(v => v.ScheduledDate >= from && v.ScheduledDate <= to &&
            (nurseId == null || v.NurseId == nurseId));
    }

    public async Task<VisitCounts> Visits(DateOnly from, DateOnly to, Guid? nurseId, CancellationToken ct) =>
        await Window(from, to, nurseId).GroupBy(v => 1).Select(g => new VisitCounts(g.Count(),
            g.Count(v => v.Status == VisitStatus.Scheduled), g.Count(v => v.Status == VisitStatus.Completed),
            g.Count(v => v.Status == VisitStatus.Cancelled), g.Count(v => v.Status == VisitStatus.Missed),
            g.Count(v => v.RequiresAttention))).SingleOrDefaultAsync(ct) ?? new(0, 0, 0, 0, 0, 0);

    public async Task<AssignmentCounts> Assignments(DateOnly from, DateOnly to, Guid? nurseId, CancellationToken ct)
    {
        Check(from, to);
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        return await db.NurseAssignments.Where(a => a.StartDate <= to && (a.EndDate == null || a.EndDate >= from)
                && (nurseId == null || a.NurseId == nurseId))
            .GroupBy(a => 1).Select(g => new AssignmentCounts(g.Count(),
                g.Count(a => a.IsActive && a.StartDate <= today && (a.EndDate == null || a.EndDate >= today)),
                g.Count(a => a.IsActive && a.StartDate > today),
                g.Count(a => !a.IsActive || a.EndDate < today))).SingleOrDefaultAsync(ct) ?? new(0, 0, 0, 0);
    }

    public Task<PagedResult<MissedRecord>> Missed(DateOnly from, DateOnly to, Guid? nurseId, int page, int size, CancellationToken ct) =>
        Page(Window(from, to, nurseId).Where(v => v.Status == VisitStatus.Missed)
            .OrderByDescending(v => v.ScheduledDate).ThenByDescending(v => v.Id)
            .Select(v => new MissedRecord(v.Id, v.ElderlyId, v.NurseId, v.ScheduledDate)), page, size, ct);

    public Task<PagedResult<DeliveryRecord>> Log(DateOnly from, DateOnly to, string? channel, string? status,
        int page, int size, CancellationToken ct)
    {
        Check(from, to);
        DateTimeOffset Midnight(DateOnly date) =>
            TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), clock.LocalTimeZone);
        var start = Midnight(from);
        var end = Midnight(to.AddDays(1));
        return Page(db.Notifications.Where(n => n.CreatedAt >= start && n.CreatedAt < end &&
                (channel == null || n.Channel == channel) && (status == null || n.Status == status))
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Select(n => new DeliveryRecord(n.Id, n.UserId, n.VisitId, n.EventType, n.Channel,
                n.Status, n.Attempts, n.CreatedAt, n.SentAt, n.ReadAt)), page, size, ct);
    }

    private static async Task<PagedResult<T>> Page<T>(IQueryable<T> query, int page, int size, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        return new(await query.Skip((page - 1) * size).Take(size).ToListAsync(ct), page, size, total);
    }
}
