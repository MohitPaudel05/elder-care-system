using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class NurseAssignmentRepository(AppDbContext db, TimeProvider timeProvider) : INurseAssignmentRepository
{
    private IQueryable<NurseAssignment> Current =>
        db.NurseAssignments.Where(NurseAssignment.EffectiveOn(DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)));

    public Task<NurseAssignment?> GetHomeVisitAsync(Guid elderlyId, Guid nurseId, CancellationToken ct) =>
        Current.AsNoTracking()
            .Include(a => a.Elderly).ThenInclude(p => p.EmergencyContacts)
            .OrderByDescending(a => a.StartDate).ThenBy(a => a.Id)
            .FirstOrDefaultAsync(a => a.ElderlyId == elderlyId && a.NurseId == nurseId &&
                db.Users.Any(u => u.Id == nurseId && u.IsActive), ct);

    public Task<NurseAssignment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.NurseAssignments
            .Include(a => a.Elderly)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<NurseAssignment?> GetActiveForElderlyAsync(Guid elderlyId, Guid? nurseId, CancellationToken ct = default) =>
        Current
            .Include(a => a.Elderly)
            .OrderByDescending(a => a.StartDate).ThenBy(a => a.Id)
            .FirstOrDefaultAsync(a => a.ElderlyId == elderlyId && (nurseId == null || a.NurseId == nurseId), ct);

    public Task<List<NurseAssignment>> ListForElderlyAsync(Guid elderlyId, CancellationToken ct = default) =>
        db.NurseAssignments
            .Include(a => a.Elderly)
            .Where(a => a.ElderlyId == elderlyId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);

    public Task<List<NurseAssignment>> ListActiveForNurseAsync(Guid nurseId, CancellationToken ct = default) =>
        Current
            .Include(a => a.Elderly)
            .Where(a => a.NurseId == nurseId)
            .OrderBy(a => a.Elderly.FullName)
            .ToListAsync(ct);

    public Task<List<NurseAssignment>> ListAllAsync(bool? onlyActive = null, CancellationToken ct = default)
    {
        var query = db.NurseAssignments.Include(a => a.Elderly).AsQueryable();

        if (onlyActive.HasValue)
            query = query.Where(a => a.IsActive == onlyActive.Value);

        return query.OrderByDescending(a => a.CreatedAt).ToListAsync(ct);
    }

    public Task<bool> HasActiveAssignmentAsync(Guid elderlyId, Guid nurseId, CancellationToken ct = default) =>
        Current.AnyAsync(a => a.ElderlyId == elderlyId && a.NurseId == nurseId, ct);

    public Task<bool> HasOverlapAsync(Guid elderlyId, Guid nurseId, DateOnly start, DateOnly? end, Guid? excludeId, CancellationToken ct = default) =>
        db.NurseAssignments.AnyAsync(NurseAssignment.Overlaps(elderlyId, nurseId, start, end, excludeId), ct);

    public Task<bool> CanManageVisitAsync(Visit visit, CancellationToken ct = default) =>
        Current.AnyAsync(a => a.Id == visit.AssignmentId && a.NurseId == visit.NurseId &&
            a.ElderlyId == visit.ElderlyId && a.StartDate <= visit.ScheduledDate &&
            (a.EndDate == null || a.EndDate >= visit.ScheduledDate), ct);

    public Task<bool> CoversVisitAsync(Guid elderlyId, Guid nurseId, DateOnly visitDate, DateOnly today, CancellationToken ct = default) =>
        db.NurseAssignments.AnyAsync(a => a.ElderlyId == elderlyId && a.NurseId == nurseId &&
            a.IsActive && a.StartDate <= visitDate && (a.EndDate == null || a.EndDate >= today), ct);

    public Task<List<NurseAssignment>> ListSchedulableAsync(DateOnly first, DateOnly last, CancellationToken ct = default) =>
        db.NurseAssignments.AsNoTracking()
            .Where(a => a.IsActive && a.StartDate <= last && (a.EndDate == null || a.EndDate >= first))
            .Where(a => db.Users.Any(u => u.Id == a.NurseId && u.IsActive))
            .OrderBy(a => a.StartDate).ThenBy(a => a.Id)
            .ToListAsync(ct);

    public void Add(NurseAssignment assignment) => db.NurseAssignments.Add(assignment);
}
