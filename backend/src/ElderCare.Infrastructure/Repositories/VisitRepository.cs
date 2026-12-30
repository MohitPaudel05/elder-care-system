using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class VisitRepository(AppDbContext db, TimeProvider timeProvider) : IVisitRepository
{
    public Task<Visit?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Visits
            .Include(v => v.Vitals)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<List<Visit>> ListByNurseAsync(
        Guid nurseId,
        VisitStatus? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        int page = 1, int? pageSize = null, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var current = db.NurseAssignments.Where(NurseAssignment.EffectiveOn(today));
        var query = db.Visits.AsNoTracking().Include(v => v.Elderly).Include(v => v.Vitals).Where(v => v.NurseId == nurseId &&
            current.Any(a => a.NurseId == nurseId && a.ElderlyId == v.ElderlyId &&
                (v.AssignmentId == null || v.AssignmentId == a.Id) &&
                a.StartDate <= v.ScheduledDate && (a.EndDate == null || v.ScheduledDate <= a.EndDate)));

        if (status.HasValue)
            query = query.Where(v => v.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(v => v.ScheduledDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(v => v.ScheduledDate <= toDate.Value);

        return PageAsync(query, page, pageSize, ct);
    }

    public Task<List<Visit>> ListByElderlyAsync(
        Guid elderlyId,
        VisitStatus? status = null,
        int page = 1, int? pageSize = null, CancellationToken ct = default)
    {
        var query = db.Visits.Include(v => v.Vitals).Where(v => v.ElderlyId == elderlyId);

        if (status.HasValue)
            query = query.Where(v => v.Status == status.Value);

        return PageAsync(query, page, pageSize, ct);
    }

    private static Task<List<Visit>> PageAsync(IQueryable<Visit> query, int page, int? size, CancellationToken ct)
    {
        var sorted = query.AsNoTracking().OrderByDescending(v => v.ScheduledDate)
            .ThenByDescending(v => v.VisitedAt).ThenByDescending(v => v.Id);
        return size is int limit
            ? sorted.Skip((page - 1) * limit).Take(limit).ToListAsync(ct)
            : sorted.ToListAsync(ct);
    }

    public Task<Visit?> GetLatestCompletedForElderlyAsync(Guid elderlyId, CancellationToken ct = default) =>
        db.Visits
            .Include(v => v.Vitals)
            .Where(v => v.ElderlyId == elderlyId && v.Status == VisitStatus.Completed)
            .OrderByDescending(v => v.VisitedAt ?? v.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public Task<List<HealthVitals>> GetVitalsHistoryForElderlyAsync(
        Guid elderlyId, int count = 30, CancellationToken ct = default) =>
        db.HealthVitals
            .Where(h => h.ElderlyId == elderlyId && h.Visit.ElderlyId == elderlyId &&
                h.Visit.Status == VisitStatus.Completed &&
                (h.SystolicBp != null || h.DiastolicBp != null || h.BloodSugar != null ||
                 h.HeartRate != null || h.TemperatureCelsius != null || h.SpO2 != null || h.WeightKg != null))
            .OrderByDescending(h => h.RecordedAt).ThenByDescending(h => h.Id)
            .Take(count)
            .ToListAsync(ct);

    public Task<List<Visit>> ListSchedulingWindowAsync(DateOnly first, DateOnly last, CancellationToken ct = default) =>
        db.Visits.Where(v => v.ScheduledDate >= first && v.ScheduledDate <= last).ToListAsync(ct);

    public void Add(Visit visit) => db.Visits.Add(visit);

    public void AddRange(IEnumerable<Visit> visits) => db.Visits.AddRange(visits);
}
