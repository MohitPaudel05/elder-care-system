using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class NurseAssignmentRepository(AppDbContext db) : INurseAssignmentRepository
{
    public Task<NurseAssignment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.NurseAssignments
            .Include(a => a.Elderly)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<NurseAssignment?> GetActiveForElderlyAsync(Guid elderlyId, CancellationToken ct = default) =>
        db.NurseAssignments
            .Include(a => a.Elderly)
            .FirstOrDefaultAsync(a => a.ElderlyId == elderlyId && a.IsActive, ct);

    public Task<List<NurseAssignment>> ListForElderlyAsync(Guid elderlyId, CancellationToken ct = default) =>
        db.NurseAssignments
            .Include(a => a.Elderly)
            .Where(a => a.ElderlyId == elderlyId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);

    public Task<List<NurseAssignment>> ListActiveForNurseAsync(Guid nurseId, CancellationToken ct = default) =>
        db.NurseAssignments
            .Include(a => a.Elderly)
            .Where(a => a.NurseId == nurseId && a.IsActive)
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
        db.NurseAssignments.AnyAsync(a => a.ElderlyId == elderlyId && a.NurseId == nurseId && a.IsActive, ct);

    public Task<bool> CoversVisitAsync(Guid elderlyId, Guid nurseId, DateOnly visitDate, DateOnly today, CancellationToken ct = default) =>
        db.NurseAssignments.AnyAsync(a => a.ElderlyId == elderlyId && a.NurseId == nurseId &&
            a.IsActive && a.StartDate <= visitDate && (a.EndDate == null || a.EndDate >= today), ct);

    public void Add(NurseAssignment assignment) => db.NurseAssignments.Add(assignment);
}
