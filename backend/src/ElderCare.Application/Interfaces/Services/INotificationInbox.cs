using ElderCare.Application.Common.Models;

namespace ElderCare.Application.Interfaces.Services;

public record AlertItem(Guid Id, Guid VisitId, string EventType, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

public interface INotificationInbox
{
    Task<PagedResult<AlertItem>> ListAsync(int page, int pageSize, CancellationToken ct);
    Task<int> CountUnreadAsync(CancellationToken ct);
    Task MarkReadAsync(Guid id, CancellationToken ct);
}
