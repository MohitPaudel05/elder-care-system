using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class NurseProfileRepository(AppDbContext db) : INurseProfileRepository
{
    public Task<NurseProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        db.NurseProfiles.FirstOrDefaultAsync(n => n.UserId == userId, ct);

    public Task<NurseProfile?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.NurseProfiles.FirstOrDefaultAsync(n => n.Id == id, ct);

    public Task<List<NurseProfile>> ListAsync(
        bool? onlyAvailable = null, string? serviceArea = null, CancellationToken ct = default)
    {
        var query = db.NurseProfiles.AsQueryable();

        if (onlyAvailable.HasValue)
            query = query.Where(n => n.IsAvailable == onlyAvailable.Value);

        if (!string.IsNullOrWhiteSpace(serviceArea))
        {
            var area = serviceArea.Trim().ToLower();
            query = query.Where(n => n.ServiceArea.ToLower().Contains(area));
        }

        return query.OrderByDescending(n => n.YearsOfExperience).ToListAsync(ct);
    }

    public Task<bool> LicenseExistsAsync(string licenseNumber, Guid? excludeUserId = null, CancellationToken ct = default)
    {
        var query = db.NurseProfiles.Where(n => n.LicenseNumber == licenseNumber);
        if (excludeUserId.HasValue)
            query = query.Where(n => n.UserId != excludeUserId.Value);

        return query.AnyAsync(ct);
    }

    public void Add(NurseProfile profile) => db.NurseProfiles.Add(profile);
}
