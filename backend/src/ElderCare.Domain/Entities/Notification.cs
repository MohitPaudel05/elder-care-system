using ElderCare.Domain.Common;

namespace ElderCare.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid VisitId { get; set; }
    public Visit Visit { get; set; } = null!;
    public string EventType { get; set; } = null!;
    public string Channel { get; set; } = null!;
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }

    public void RecordFailure(DateTimeOffset now)
    {
        Attempts++;
        Status = Attempts >= 5 ? "Failed" : "Pending";
        NextAttemptAt = Attempts >= 5 ? null : now.AddMinutes(1 << (Attempts - 1));
    }
}
