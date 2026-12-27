using System.Linq.Expressions;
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

    public static Expression<Func<NurseAssignment, bool>> EffectiveOn(DateOnly date) =>
        a => a.IsActive && a.StartDate <= date && (a.EndDate == null || a.EndDate >= date);

    public static Expression<Func<NurseAssignment, bool>> Overlaps(
        Guid elderlyId, Guid nurseId, DateOnly start, DateOnly? end, Guid? excludeId) =>
        a => a.IsActive && a.ElderlyId == elderlyId && a.NurseId == nurseId && a.Id != excludeId &&
             (end == null || a.StartDate <= end) && (a.EndDate == null || a.EndDate >= start);

    public void EndAssignment(DateOnly endDate)
    {
        EndDate = endDate;
        IsActive = false;
    }
}
