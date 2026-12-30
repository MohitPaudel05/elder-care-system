using ElderCare.Application.Features.Visits;
using ElderCare.Domain.Enums;

namespace ElderCare.Application.Interfaces.Services;

public interface IVisitService
{
    Task<VisitResponse> CompleteVisitAsync(Guid visitId, CompleteVisitRequest request, CancellationToken ct = default);
    Task<VisitResponse> CreateAdHocVisitAsync(CreateAdHocVisitRequest request, CancellationToken ct = default);
    Task CancelVisitAsync(Guid visitId, CancelVisitRequest request, CancellationToken ct = default);
    Task<VisitResponse> GetByIdAsync(Guid visitId, CancellationToken ct = default);
    Task<List<VisitResponse>> ListNurseVisitsAsync(
        VisitStatus? status = null, DateOnly? fromDate = null, DateOnly? toDate = null, int page = 1, int? pageSize = null, CancellationToken ct = default);
    Task<List<VisitResponse>> ListElderlyVisitsAsync(
        Guid elderlyId, VisitStatus? status = null, int page = 1, int? pageSize = null, CancellationToken ct = default);
    Task<VisitResponse?> GetLatestCompletedVisitAsync(Guid elderlyId, CancellationToken ct = default);
    Task<List<VitalsHistoryPointResponse>> GetVitalsHistoryAsync(
        Guid elderlyId, int count = 30, CancellationToken ct = default);
}
