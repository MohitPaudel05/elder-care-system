using ElderCare.Application.Common.Models;

namespace ElderCare.Application.Features.Users;

public interface IUserManagementService
{
    Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<PagedResult<UserResponse>> ListAsync(string? role, int page, int pageSize, CancellationToken ct = default);
    Task<Dictionary<Guid, UserResponse>> GetNursesAsync(IEnumerable<Guid> ids, CancellationToken ct);
    Task<UserResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
}
