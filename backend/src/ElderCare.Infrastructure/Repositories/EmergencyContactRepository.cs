using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ElderCare.Infrastructure.Repositories;

public class EmergencyContactRepository(AppDbContext db) : IEmergencyContactRepository
{
    public Task<List<EmergencyContact>> ListByElderlyIdAsync(Guid elderlyId, CancellationToken ct = default) =>
        db.EmergencyContacts
            .Where(e => e.ElderlyId == elderlyId)
            .OrderBy(e => e.Priority)
            .ThenBy(e => e.CreatedAt)
            .ToListAsync(ct);

    public Task<EmergencyContact?> GetByIdAsync(Guid contactId, CancellationToken ct = default) =>
        db.EmergencyContacts.FirstOrDefaultAsync(e => e.Id == contactId, ct);

    public Task<int> CountByElderlyIdAsync(Guid elderlyId, CancellationToken ct = default) =>
        db.EmergencyContacts.CountAsync(e => e.ElderlyId == elderlyId, ct);

    public void Add(EmergencyContact contact) => db.EmergencyContacts.Add(contact);

    public void Remove(EmergencyContact contact) => db.EmergencyContacts.Remove(contact);
}
