using ElderCare.Domain.Entities;

namespace ElderCare.Application.Interfaces.Repositories;

public interface INurseProfileRepository
{
    Task<NurseProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<NurseProfile?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<NurseProfile>> ListAsync(bool? onlyAvailable = null, string? serviceArea = null, CancellationToken ct = default);
    Task<bool> LicenseExistsAsync(string licenseNumber, Guid? excludeUserId = null, CancellationToken ct = default);
    void Add(NurseProfile profile);
}
