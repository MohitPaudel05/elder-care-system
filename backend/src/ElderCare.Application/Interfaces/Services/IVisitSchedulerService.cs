namespace ElderCare.Application.Interfaces.Services;

public interface IVisitSchedulerService
{
    Task<int> GenerateRecurringVisitsAsync(int weeksAhead = 2, CancellationToken ct = default);
}
