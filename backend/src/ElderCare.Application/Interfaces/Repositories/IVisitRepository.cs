using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;

namespace ElderCare.Application.Interfaces.Repositories;

public interface IVisitRepository
{
    Task<Visit?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<Visit>> ListByNurseAsync(
        Guid nurseId,
        VisitStatus? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
    Task<List<Visit>> ListByElderlyAsync(
        Guid elderlyId,
        VisitStatus? status = null,
        CancellationToken ct = default);
    Task<Visit?> GetLatestCompletedForElderlyAsync(Guid elderlyId, CancellationToken ct = default);
    Task<List<HealthVitals>> GetVitalsHistoryForElderlyAsync(Guid elderlyId, int count = 30, CancellationToken ct = default);
    Task<bool> ExistsScheduledVisitAsync(Guid elderlyId, Guid nurseId, DateOnly scheduledDate, CancellationToken ct = default);
    void Add(Visit visit);
    void AddRange(IEnumerable<Visit> visits);
}
