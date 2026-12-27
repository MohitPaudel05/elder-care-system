using ElderCare.Application.Common.Models;

namespace ElderCare.Application.Interfaces.Services;

public record VisitCounts(int Total, int Scheduled, int Completed, int Cancelled, int Missed, int Flagged);
public record AssignmentCounts(int Total, int Current, int Upcoming, int Ended);
public record MissedRecord(Guid VisitId, Guid ElderlyId, Guid NurseId, DateOnly ScheduledDate);
public record DeliveryRecord(Guid Id, Guid UserId, Guid VisitId, string EventType, string Channel,
    string Status, int Attempts, DateTimeOffset CreatedAt, DateTimeOffset? SentAt, DateTimeOffset? ReadAt);

public interface IAdminReports
{
    Task<VisitCounts> Visits(DateOnly from, DateOnly to, Guid? nurseId, CancellationToken ct);
    Task<AssignmentCounts> Assignments(DateOnly from, DateOnly to, Guid? nurseId, CancellationToken ct);
    Task<PagedResult<MissedRecord>> Missed(DateOnly from, DateOnly to, Guid? nurseId, int page, int size, CancellationToken ct);
    Task<PagedResult<DeliveryRecord>> Log(DateOnly from, DateOnly to, string? channel, string? status, int page, int size, CancellationToken ct);
}
