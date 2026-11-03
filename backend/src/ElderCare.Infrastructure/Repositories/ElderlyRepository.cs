using ElderCare.Application.Common.Models;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class ElderlyRepository(AppDbContext db) : IElderlyRepository
{
    public Task<Elderly?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.ElderlyProfiles
            .Include(e => e.Links)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<Elderly?> GetForFamilyAsync(Guid id, Guid familyUserId, CancellationToken ct = default) =>
        db.ElderlyProfiles
            .Include(e => e.Links)
            .FirstOrDefaultAsync(e => e.Id == id && e.Links.Any(l => l.UserId == familyUserId), ct);

    public Task<PagedResult<Elderly>> ListAllAsync(int page, int pageSize, CancellationToken ct = default) =>
        ListAsync(db.ElderlyProfiles, page, pageSize, ct);

    public Task<PagedResult<Elderly>> ListForFamilyAsync(
        Guid familyUserId, int page, int pageSize, CancellationToken ct = default) =>
        ListAsync(db.ElderlyProfiles.Where(e => e.Links.Any(l => l.UserId == familyUserId)), page, pageSize, ct);

    public void Add(Elderly elderly) => db.ElderlyProfiles.Add(elderly);

    private static async Task<PagedResult<Elderly>> ListAsync(
        IQueryable<Elderly> query, int page, int pageSize, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);

        var items = await query
            .Include(e => e.Links)
            .OrderBy(e => e.FullName).ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Elderly>(items, page, pageSize, total);
    }
}