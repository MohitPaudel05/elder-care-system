using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.ElderlyProfiles;

namespace ElderCare.Application.Interfaces.Services;

public interface IElderlyService
{
    Task<ElderlyResponse> CreateAsync(CreateElderlyRequest request, CancellationToken ct = default);
    Task<PagedResult<ElderlyResponse>> ListAsync(int page, int pageSize, CancellationToken ct = default);
    Task<ElderlyResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<ElderlyResponse> UpdateAsync(Guid id, UpdateElderlyRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}