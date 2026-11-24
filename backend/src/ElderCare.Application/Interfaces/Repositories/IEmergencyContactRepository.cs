using ElderCare.Domain.Entities;

namespace ElderCare.Application.Interfaces.Repositories;

public interface IEmergencyContactRepository
{
    Task<List<EmergencyContact>> ListByElderlyIdAsync(Guid elderlyId, CancellationToken ct = default);
    Task<EmergencyContact?> GetByIdAsync(Guid contactId, CancellationToken ct = default);
    Task<int> CountByElderlyIdAsync(Guid elderlyId, CancellationToken ct = default);
    void Add(EmergencyContact contact);
    void Remove(EmergencyContact contact);
}
