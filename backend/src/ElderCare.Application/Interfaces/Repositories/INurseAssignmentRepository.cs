using ElderCare.Domain.Entities;

namespace ElderCare.Application.Interfaces.Repositories;

public interface INurseAssignmentRepository
{
    Task<NurseAssignment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<NurseAssignment?> GetActiveForElderlyAsync(Guid elderlyId, CancellationToken ct = default);
    Task<List<NurseAssignment>> ListForElderlyAsync(Guid elderlyId, CancellationToken ct = default);
    Task<List<NurseAssignment>> ListActiveForNurseAsync(Guid nurseId, CancellationToken ct = default);
    Task<List<NurseAssignment>> ListAllAsync(bool? onlyActive = null, CancellationToken ct = default);
    Task<bool> HasActiveAssignmentAsync(Guid elderlyId, Guid nurseId, CancellationToken ct = default);
    Task<bool> CoversVisitAsync(Guid elderlyId, Guid nurseId, DateOnly visitDate, DateOnly today, CancellationToken ct = default);
    void Add(NurseAssignment assignment);
}
