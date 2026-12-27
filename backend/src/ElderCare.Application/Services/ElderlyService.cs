using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.ElderlyProfiles;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;

using FluentValidation;

namespace ElderCare.Application.Services;

public class ElderlyService(
    IElderlyRepository elderly,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IValidator<CreateElderlyRequest> createValidator,
    IValidator<UpdateElderlyRequest> updateValidator) : IElderlyService
{
    public async Task<ElderlyResponse> CreateAsync(CreateElderlyRequest request, CancellationToken ct = default)
    {
        var userId = RequireUserId();
        if (currentUser.Role != Roles.Family)
            throw new ForbiddenException("Only family members can register a parent.");

        await createValidator.ValidateAndThrowAsync(request, ct);

        var entity = new Elderly();
        Apply(entity, request);
        entity.Links.Add(new FamilyElderly
        {
            UserId = userId,
            Relation = request.Relation.Trim(),
            IsPrimary = true
        });

        elderly.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);

        return ToResponse(entity, userId);
    }

    public async Task<PagedResult<ElderlyResponse>> ListAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var userId = RequireUserId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = currentUser.Role switch
        {
            Roles.Admin => await elderly.ListAllAsync(page, pageSize, ct),
            Roles.Family => await elderly.ListForFamilyAsync(userId, page, pageSize, ct),
            _ => throw new ForbiddenException("You do not have access to parent profiles.")
        };

        var items = result.Items.Select(e => ToResponse(e, userId)).ToList();
        return new PagedResult<ElderlyResponse>(items, result.Page, result.PageSize, result.TotalCount);
    }

    public async Task<ElderlyResponse> GetAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await GetAccessibleAsync(id, ct);
        return ToResponse(entity, RequireUserId());
    }

    public async Task<ElderlyResponse> UpdateAsync(Guid id, UpdateElderlyRequest request, CancellationToken ct = default)
    {
        // Ownership first, so a stranger gets 404 regardless of what they send
        var entity = await GetAccessibleAsync(id, ct);
        if (currentUser.Role == Roles.Family && !entity.Links.Any(l => l.UserId == RequireUserId() && l.IsPrimary))
            throw new ForbiddenException("Only the primary family member can edit this profile.");
        await updateValidator.ValidateAndThrowAsync(request, ct);

        Apply(entity, request);
        await unitOfWork.SaveChangesAsync(ct);

        return ToResponse(entity, RequireUserId());
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var userId = RequireUserId();
        var entity = await GetAccessibleAsync(id, ct);

        if (currentUser.Role == Roles.Family && !entity.Links.Any(l => l.UserId == userId && l.IsPrimary))
            throw new ForbiddenException("Only the family member who registered this parent can delete the profile.");

        entity.SoftDelete(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
    }

    // The ownership rule: admins see every parent, family members only the ones linked to them.
    // Anything else looks exactly like a parent that does not exist.
    private async Task<Elderly> GetAccessibleAsync(Guid id, CancellationToken ct)
    {
        var userId = RequireUserId();

        var entity = currentUser.Role switch
        {
            Roles.Admin => await elderly.GetByIdAsync(id, ct),
            Roles.Family => await elderly.GetForFamilyAsync(id, userId, ct),
            _ => throw new ForbiddenException("You do not have access to parent profiles.")
        };

        return entity ?? throw new NotFoundException("Parent not found.");
    }

    private Guid RequireUserId() =>
        currentUser.UserId ?? throw new UnauthorizedException("Invalid token.");

    private static void Apply(Elderly entity, IElderlyDetails details)
    {
        if (details.FullName != null)
            entity.FullName = details.FullName.Trim();
        if (details.DateOfBirth != null)
            entity.DateOfBirth = details.DateOfBirth.Value;
        if (details.Gender != null)
            entity.Gender = Enum.Parse<Gender>(details.Gender.Trim(), ignoreCase: true);
        if (details.Address != null)
            entity.Address = details.Address.Trim();
        if (details.BloodGroup != null)
            entity.BloodGroup = Clean(details.BloodGroup)?.ToUpperInvariant();
        if (details.MedicalConditions != null)
            entity.MedicalConditions = Clean(details.MedicalConditions);
        if (details.Allergies != null)
            entity.Allergies = Clean(details.Allergies);
        if (details.Medications != null)
            entity.Medications = Clean(details.Medications);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ElderlyResponse ToResponse(Elderly e, Guid userId)
    {
        var link = e.Links.FirstOrDefault(l => l.UserId == userId);
        return new ElderlyResponse(
            e.Id, e.FullName, e.DateOfBirth, e.Gender.ToString(), e.Address,
            e.BloodGroup, e.MedicalConditions, e.Allergies, e.Medications,
            link?.Relation, link?.IsPrimary ?? false, e.CreatedAt);
    }
}