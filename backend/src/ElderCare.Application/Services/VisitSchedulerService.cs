using ElderCare.Application.Features.NurseAssignments;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;

namespace ElderCare.Application.Services;

public class VisitSchedulerService(
    INurseAssignmentRepository assignments,
    IVisitRepository visits,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IVisitSchedulerService
{
    public async Task<int> GenerateRecurringVisitsAsync(int weeksAhead = 2, CancellationToken ct = default)
    {
        weeksAhead = Math.Clamp(weeksAhead, 1, 8);
        var first = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var last = first.AddDays(weeksAhead * 7 - 1);
        var eligible = await assignments.ListSchedulableAsync(first, last, ct);
        var existing = await visits.ListSchedulingWindowAsync(first, last, ct);
        var planned = new Dictionary<(Guid Assignment, DateOnly Date), NurseAssignment>();
        var invalid = new HashSet<Guid>();

        foreach (var assignment in eligible)
        {
            ct.ThrowIfCancellationRequested();
            var days = assignment.RecurringDays.Split(',', StringSplitOptions.TrimEntries).ToList();
            if (!WeeklySchedule.IsValid(assignment.VisitFrequencyPerWeek, days))
            {
                // Leave existing visits alone until an administrator fixes the legacy schedule.
                invalid.Add(assignment.Id);
                continue;
            }

            var weekdays = days.Select(day => Enum.Parse<DayOfWeek>(day, true)).ToHashSet();
            for (var date = first; date <= last; date = date.AddDays(1))
            {
                if (date >= assignment.StartDate && (assignment.EndDate == null || date <= assignment.EndDate) && weekdays.Contains(date.DayOfWeek))
                    planned.TryAdd((assignment.Id, date), assignment);
            }
        }

        var changed = false;
        var occupied = new HashSet<(Guid Parent, Guid Nurse, DateOnly Date)>();
        foreach (var visit in existing)
        {
            if (visit.AssignmentId is Guid id)
            {
                // Any prior outcome, including cancellation, consumes this occurrence.
                var expected = planned.Remove((id, visit.ScheduledDate));
                if (!expected && !invalid.Contains(id) && visit.Status == VisitStatus.Scheduled)
                    changed |= visit.TryCancel("Assignment or weekly schedule changed.");
            }

            if (visit.Status != VisitStatus.Cancelled)
                occupied.Add((visit.ElderlyId, visit.NurseId, visit.ScheduledDate));
        }

        var additions = new List<Visit>();
        foreach (var (key, assignment) in planned)
        {
            if (!occupied.Add((assignment.ElderlyId, assignment.NurseId, key.Date)))
                continue;

            additions.Add(new Visit
            {
                ElderlyId = assignment.ElderlyId,
                NurseId = assignment.NurseId,
                AssignmentId = assignment.Id,
                ScheduledDate = key.Date
            });
        }

        if (additions.Count > 0)
            visits.AddRange(additions);
        if (changed || additions.Count > 0)
            await unitOfWork.SaveChangesAsync(ct);

        return additions.Count;
    }
}
