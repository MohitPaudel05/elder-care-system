using ElderCare.Application.Features.EmergencyContacts;

namespace ElderCare.Application.Interfaces.Services;

public interface IEmergencyContactService
{
    Task<EmergencyContactResponse> CreateAsync(
        Guid elderlyId, CreateEmergencyContactRequest request, CancellationToken ct = default);

    Task<List<EmergencyContactResponse>> ListAsync(
        Guid elderlyId, CancellationToken ct = default);

    Task<EmergencyContactResponse> GetByIdAsync(
        Guid elderlyId, Guid contactId, CancellationToken ct = default);

    Task<EmergencyContactResponse> UpdateAsync(
        Guid elderlyId, Guid contactId, UpdateEmergencyContactRequest request, CancellationToken ct = default);

    Task DeleteAsync(
        Guid elderlyId, Guid contactId, CancellationToken ct = default);
}
