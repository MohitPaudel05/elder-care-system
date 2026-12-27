using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.EmergencyContacts;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using FluentValidation;

namespace ElderCare.Application.Services;

public class EmergencyContactService(
    IEmergencyContactRepository emergencyContacts,
    IElderlyRepository elderly,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<CreateEmergencyContactRequest> createValidator,
    IValidator<UpdateEmergencyContactRequest> updateValidator) : IEmergencyContactService
{
    private const int MaxContactsPerElderly = 2;

    public async Task<EmergencyContactResponse> CreateAsync(
        Guid elderlyId, CreateEmergencyContactRequest request, CancellationToken ct = default)
    {
        await EnsureAccessAsync(elderlyId, ct, write: true);
        await createValidator.ValidateAndThrowAsync(request, ct);

        var existingCount = await emergencyContacts.CountByElderlyIdAsync(elderlyId, ct);
        if (existingCount >= MaxContactsPerElderly)
        {
            throw new ConflictException($"An elderly profile cannot have more than {MaxContactsPerElderly} emergency contacts.");
        }

        var contact = new EmergencyContact
        {
            ElderlyId = elderlyId,
            Name = request.Name.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Relationship = request.Relationship.Trim(),
            IsPrimary = request.IsPrimary,
            Priority = request.Priority
        };

        emergencyContacts.Add(contact);
        await unitOfWork.SaveChangesAsync(ct);

        return ToResponse(contact);
    }

    public async Task<List<EmergencyContactResponse>> ListAsync(
        Guid elderlyId, CancellationToken ct = default)
    {
        await EnsureAccessAsync(elderlyId, ct);
        var contacts = await emergencyContacts.ListByElderlyIdAsync(elderlyId, ct);
        return contacts.Select(ToResponse).ToList();
    }

    public async Task<EmergencyContactResponse> GetByIdAsync(
        Guid elderlyId, Guid contactId, CancellationToken ct = default)
    {
        await EnsureAccessAsync(elderlyId, ct);
        var contact = await emergencyContacts.GetByIdAsync(contactId, ct);
        if (contact == null || contact.ElderlyId != elderlyId)
            throw new NotFoundException("Emergency contact not found.");

        return ToResponse(contact);
    }

    public async Task<EmergencyContactResponse> UpdateAsync(
        Guid elderlyId, Guid contactId, UpdateEmergencyContactRequest request, CancellationToken ct = default)
    {
        await EnsureAccessAsync(elderlyId, ct, write: true);
        await updateValidator.ValidateAndThrowAsync(request, ct);

        var contact = await emergencyContacts.GetByIdAsync(contactId, ct);
        if (contact == null || contact.ElderlyId != elderlyId)
            throw new NotFoundException("Emergency contact not found.");

        if (request.Name != null)
            contact.Name = request.Name.Trim();
        if (request.PhoneNumber != null)
            contact.PhoneNumber = request.PhoneNumber.Trim();
        if (request.Relationship != null)
            contact.Relationship = request.Relationship.Trim();
        if (request.IsPrimary.HasValue)
            contact.IsPrimary = request.IsPrimary.Value;
        if (request.Priority.HasValue)
            contact.Priority = request.Priority.Value;

        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(contact);
    }

    public async Task DeleteAsync(
        Guid elderlyId, Guid contactId, CancellationToken ct = default)
    {
        await EnsureAccessAsync(elderlyId, ct, write: true);
        var contact = await emergencyContacts.GetByIdAsync(contactId, ct);
        if (contact == null || contact.ElderlyId != elderlyId)
            throw new NotFoundException("Emergency contact not found.");

        emergencyContacts.Remove(contact);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task EnsureAccessAsync(Guid elderlyId, CancellationToken ct, bool write = false)
    {
        var userId = RequireUserId();
        var entity = currentUser.Role switch
        {
            Roles.Admin => await elderly.GetByIdAsync(elderlyId, ct),
            Roles.Family => await elderly.GetForFamilyAsync(elderlyId, userId, ct),
            _ => throw new ForbiddenException("You do not have access to this profile.")
        };

        if (entity == null)
            throw new NotFoundException("Parent not found.");
        if (write && !entity.Links.Any(l => l.UserId == userId && l.IsPrimary))
            throw new ForbiddenException("Only the primary family member can edit contacts.");
    }

    private Guid RequireUserId() =>
        currentUser.UserId ?? throw new UnauthorizedException("Invalid token.");

    private static EmergencyContactResponse ToResponse(EmergencyContact c) =>
        new(c.Id, c.ElderlyId, c.Name, c.PhoneNumber, c.Relationship, c.IsPrimary, c.Priority, c.CreatedAt);
}
