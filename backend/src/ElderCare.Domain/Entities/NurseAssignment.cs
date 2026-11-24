using ElderCare.Domain.Common;

namespace ElderCare.Domain.Entities;

public class NurseAssignment : BaseEntity
{
    public Guid ElderlyId { get; set; }
    public Elderly Elderly { get; set; } = null!;

    public Guid NurseId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int VisitFrequencyPerWeek { get; set; } = 1;
    public string RecurringDays { get; set; } = string.Empty; // e.g. "Sunday,Thursday"
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public void EndAssignment(DateOnly endDate)
    {
        EndDate = endDate;
        IsActive = false;
    }
}
