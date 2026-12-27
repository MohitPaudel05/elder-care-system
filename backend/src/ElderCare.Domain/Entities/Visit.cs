using ElderCare.Domain.Common;
using ElderCare.Domain.Enums;

namespace ElderCare.Domain.Entities;

public class Visit : BaseEntity
{
    public Guid ElderlyId { get; set; }
    public Elderly Elderly { get; set; } = null!;

    public Guid NurseId { get; set; }
    public Guid? AssignmentId { get; set; }

    public DateOnly ScheduledDate { get; set; }
    public DateTimeOffset? VisitedAt { get; set; }
    public VisitStatus Status { get; set; } = VisitStatus.Scheduled;

    public string? GeneralCondition { get; set; }
    public string? Observations { get; set; }

    public bool RequiresAttention { get; set; }
    public string? AttentionDetails { get; set; }

    public bool AlertsQueued { get; set; }
    public HealthVitals? Vitals { get; set; }

    public bool TryComplete(
        DateTimeOffset visitedAt,
        string? generalCondition,
        string? observations,
        bool requiresAttention,
        string? attentionDetails,
        HealthVitals? vitals)
    {
        if (Status != VisitStatus.Scheduled)
            return false;

        Status = VisitStatus.Completed;
        VisitedAt = visitedAt;
        GeneralCondition = generalCondition;
        Observations = observations;
        RequiresAttention = requiresAttention;
        AttentionDetails = attentionDetails;
        if (vitals != null)
        {
            vitals.VisitId = Id;
            vitals.ElderlyId = ElderlyId;
            Vitals = vitals;
        }
        return true;
    }

    public bool TryCancel(string reason)
    {
        if (Status != VisitStatus.Scheduled)
            return false;

        Status = VisitStatus.Cancelled;
        Observations = string.IsNullOrWhiteSpace(Observations)
            ? $"Cancellation reason: {reason}"
            : $"{Observations} | Cancellation reason: {reason}";
        return true;
    }
}
