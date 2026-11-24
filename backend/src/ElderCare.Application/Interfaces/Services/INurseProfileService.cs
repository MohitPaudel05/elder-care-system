using ElderCare.Application.Features.NurseProfiles;

namespace ElderCare.Application.Interfaces.Services;

public interface INurseProfileService
{
    Task<NurseProfileResponse> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<NurseProfileResponse> CreateOrUpdateProfileAsync(Guid userId, CreateNurseProfileRequest request, CancellationToken ct = default);
    Task<NurseProfileResponse> UpdateProfileAsync(Guid userId, UpdateNurseProfileRequest request, CancellationToken ct = default);
    Task<List<NurseProfileResponse>> ListNursesAsync(bool? onlyAvailable = null, string? serviceArea = null, CancellationToken ct = default);
}
