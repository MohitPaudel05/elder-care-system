using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Services;

public sealed class NotificationInbox(AppDbContext db, ICurrentUser current, TimeProvider clock) : INotificationInbox
{
    private IQueryable<Notification> Mine()
    {
        var id = current.UserId ?? throw new UnauthorizedException("Invalid session.");
        var admin = current.Role == Roles.Admin;
        return db.Notifications.Where(n => n.UserId == id && n.Channel == "InApp" &&
            (admin || db.FamilyElderlyLinks.Any(l => l.UserId == id && l.ElderlyId == n.Visit.ElderlyId)));
    }

    public async Task<PagedResult<AlertItem>> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        var query = Mine();
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new AlertItem(n.Id, n.VisitId, n.EventType, n.CreatedAt, n.ReadAt)).ToListAsync(ct);
        return new(items, page, pageSize, total);
    }

    public Task<int> CountUnreadAsync(CancellationToken ct) => Mine().CountAsync(n => n.ReadAt == null, ct);

    public async Task MarkReadAsync(Guid id, CancellationToken ct)
    {
        var alert = await Mine().SingleOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException("Notification not found.");
        alert.ReadAt ??= clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }
}
