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
        var activeAssignments = await assignments.ListAllAsync(onlyActive: true, ct);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().DateTime);
        var endDate = today.AddDays(weeksAhead * 7);

        var newVisits = new List<Visit>();

        foreach (var assignment in activeAssignments)
        {
            if (string.IsNullOrWhiteSpace(assignment.RecurringDays))
                continue;

            var targetDays = assignment.RecurringDays
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(d => Enum.TryParse<DayOfWeek>(d, true, out var dow) ? (DayOfWeek?)dow : null)
                .Where(d => d.HasValue)
                .Select(d => d!.Value)
                .ToHashSet();

            if (targetDays.Count == 0)
                continue;

            for (var date = today; date <= endDate; date = date.AddDays(1))
            {
                if (date < assignment.StartDate)
                    continue;

                if (assignment.EndDate.HasValue && date > assignment.EndDate.Value)
                    continue;

                if (!targetDays.Contains(date.DayOfWeek))
                    continue;

                var exists = await visits.ExistsScheduledVisitAsync(assignment.ElderlyId, assignment.NurseId, date, ct);
                if (exists)
                    continue;

                newVisits.Add(new Visit
                {
                    ElderlyId = assignment.ElderlyId,
                    NurseId = assignment.NurseId,
                    AssignmentId = assignment.Id,
                    ScheduledDate = date,
                    Status = VisitStatus.Scheduled
                });
            }
        }

        if (newVisits.Count > 0)
        {
            visits.AddRange(newVisits);
            await unitOfWork.SaveChangesAsync(ct);
        }

        return newVisits.Count;
    }
}
