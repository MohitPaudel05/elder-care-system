using ElderCare.Application.Features.NurseAssignments;

namespace ElderCare.Application.Interfaces.Services;

public interface INurseAssignmentService
{
    Task<NurseParentResponse> GetHomeVisitAsync(Guid elderlyId, CancellationToken ct);
    Task<NurseAssignmentResponse> AssignNurseAsync(CreateNurseAssignmentRequest request, CancellationToken ct = default);
    Task<NurseAssignmentResponse> UpdateAssignmentAsync(Guid id, UpdateNurseAssignmentRequest request, CancellationToken ct = default);
    Task EndAssignmentAsync(Guid id, CancellationToken ct = default);
    Task<NurseAssignmentResponse> GetActiveForElderlyAsync(Guid elderlyId, CancellationToken ct = default);
    Task<List<NurseAssignmentResponse>> ListForElderlyAsync(Guid elderlyId, CancellationToken ct = default);
    Task<List<NurseAssignmentResponse>> ListMyAssignmentsAsync(CancellationToken ct = default);
    Task<List<NurseAssignmentResponse>> ListAllAsync(bool? onlyActive = null, CancellationToken ct = default);
}
