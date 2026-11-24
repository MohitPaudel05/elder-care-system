using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.NurseAssignments;
using ElderCare.Application.Features.Users;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using FluentValidation;

namespace ElderCare.Application.Services;

public class NurseAssignmentService(
    INurseAssignmentRepository assignments,
    IElderlyRepository elderly,
    IUserManagementService userManagement,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IValidator<CreateNurseAssignmentRequest> createValidator,
    IValidator<UpdateNurseAssignmentRequest> updateValidator) : INurseAssignmentService
{
    public async Task<NurseAssignmentResponse> AssignNurseAsync(
        CreateNurseAssignmentRequest request, CancellationToken ct = default)
    {
        if (currentUser.Role != Roles.Admin)
            throw new ForbiddenException("Only administrators can assign nurses to elderly parents.");

        await createValidator.ValidateAndThrowAsync(request, ct);

        var parent = await elderly.GetByIdAsync(request.ElderlyId, ct)
            ?? throw new NotFoundException("Parent profile not found.");

        var nurseUser = await userManagement.GetAsync(request.NurseId, ct);
        if (nurseUser.Role != Roles.Nurse)
            throw new ConflictException("The selected user does not have the Nurse role.");

        if (!nurseUser.IsActive)
            throw new ConflictException("Cannot assign an inactive nurse.");

        // Check if there is already an active assignment for this elderly & nurse
        if (await assignments.HasActiveAssignmentAsync(request.ElderlyId, request.NurseId, ct))
            throw new ConflictException("This nurse is already actively assigned to this elderly parent.");

        var assignment = new NurseAssignment
        {
            ElderlyId = request.ElderlyId,
            NurseId = request.NurseId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            VisitFrequencyPerWeek = request.VisitFrequencyPerWeek,
            RecurringDays = string.Join(",", request.RecurringDays.Select(d => d.Trim())),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            IsActive = true
        };

        assignments.Add(assignment);
        await unitOfWork.SaveChangesAsync(ct);

        return ToResponse(assignment, parent.FullName, nurseUser.FullName, nurseUser.PhoneNumber);
    }

    public async Task<NurseAssignmentResponse> UpdateAssignmentAsync(
        Guid id, UpdateNurseAssignmentRequest request, CancellationToken ct = default)
    {
        if (currentUser.Role != Roles.Admin)
            throw new ForbiddenException("Only administrators can modify nurse assignments.");

        await updateValidator.ValidateAndThrowAsync(request, ct);

        var assignment = await assignments.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Nurse assignment not found.");

        if (request.EndDate.HasValue)
        {
            if (request.EndDate.Value < assignment.StartDate)
                throw new ConflictException("End date cannot be earlier than assignment start date.");
            assignment.EndDate = request.EndDate.Value;
        }

        if (request.VisitFrequencyPerWeek.HasValue)
            assignment.VisitFrequencyPerWeek = request.VisitFrequencyPerWeek.Value;

        if (request.RecurringDays != null)
            assignment.RecurringDays = string.Join(",", request.RecurringDays.Select(d => d.Trim()));

        if (request.Notes != null)
            assignment.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        if (request.IsActive.HasValue)
            assignment.IsActive = request.IsActive.Value;

        await unitOfWork.SaveChangesAsync(ct);

        var parent = await elderly.GetByIdAsync(assignment.ElderlyId, ct);
        var nurseUser = await userManagement.GetAsync(assignment.NurseId, ct);

        return ToResponse(assignment, parent?.FullName ?? "Unknown", nurseUser.FullName, nurseUser.PhoneNumber);
    }

    public async Task EndAssignmentAsync(Guid id, CancellationToken ct = default)
    {
        if (currentUser.Role != Roles.Admin)
            throw new ForbiddenException("Only administrators can end nurse assignments.");

        var assignment = await assignments.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Nurse assignment not found.");

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().DateTime);
        assignment.EndAssignment(today);

        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<NurseAssignmentResponse> GetActiveForElderlyAsync(Guid elderlyId, CancellationToken ct = default)
    {
        await EnsureAccessToElderlyAsync(elderlyId, ct);

        var assignment = await assignments.GetActiveForElderlyAsync(elderlyId, ct)
            ?? throw new NotFoundException("No active nurse assignment found for this parent.");

        var parent = await elderly.GetByIdAsync(elderlyId, ct);
        var nurseUser = await userManagement.GetAsync(assignment.NurseId, ct);

        return ToResponse(assignment, parent?.FullName ?? "Unknown", nurseUser.FullName, nurseUser.PhoneNumber);
    }

    public async Task<List<NurseAssignmentResponse>> ListForElderlyAsync(Guid elderlyId, CancellationToken ct = default)
    {
        await EnsureAccessToElderlyAsync(elderlyId, ct);

        var list = await assignments.ListForElderlyAsync(elderlyId, ct);
        var parent = await elderly.GetByIdAsync(elderlyId, ct);

        var responses = new List<NurseAssignmentResponse>();
        foreach (var assignment in list)
        {
            var nurseUser = await userManagement.GetAsync(assignment.NurseId, ct);
            responses.Add(ToResponse(assignment, parent?.FullName ?? "Unknown", nurseUser.FullName, nurseUser.PhoneNumber));
        }

        return responses;
    }

    public async Task<List<NurseAssignmentResponse>> ListMyAssignmentsAsync(CancellationToken ct = default)
    {
        var nurseId = RequireUserId();
        if (currentUser.Role != Roles.Nurse)
            throw new ForbiddenException("Only nurses can view their assigned clients.");

        var list = await assignments.ListActiveForNurseAsync(nurseId, ct);
        var nurseUser = await userManagement.GetAsync(nurseId, ct);

        var responses = new List<NurseAssignmentResponse>();
        foreach (var assignment in list)
        {
            var parent = await elderly.GetByIdAsync(assignment.ElderlyId, ct);
            responses.Add(ToResponse(assignment, parent?.FullName ?? "Unknown", nurseUser.FullName, nurseUser.PhoneNumber));
        }

        return responses;
    }

    public async Task<List<NurseAssignmentResponse>> ListAllAsync(bool? onlyActive = null, CancellationToken ct = default)
    {
        if (currentUser.Role != Roles.Admin)
            throw new ForbiddenException("Only administrators can view all nurse assignments.");

        var list = await assignments.ListAllAsync(onlyActive, ct);
        var responses = new List<NurseAssignmentResponse>();

        foreach (var assignment in list)
        {
            var parent = await elderly.GetByIdAsync(assignment.ElderlyId, ct);
            var nurseUser = await userManagement.GetAsync(assignment.NurseId, ct);
            responses.Add(ToResponse(assignment, parent?.FullName ?? "Unknown", nurseUser.FullName, nurseUser.PhoneNumber));
        }

        return responses;
    }

    private async Task EnsureAccessToElderlyAsync(Guid elderlyId, CancellationToken ct)
    {
        var userId = RequireUserId();
        var entity = currentUser.Role switch
        {
            Roles.Admin => await elderly.GetByIdAsync(elderlyId, ct),
            Roles.Family => await elderly.GetForFamilyAsync(elderlyId, userId, ct),
            Roles.Nurse => (await assignments.HasActiveAssignmentAsync(elderlyId, userId, ct))
                ? await elderly.GetByIdAsync(elderlyId, ct)
                : null,
            _ => throw new ForbiddenException("Access denied.")
        };

        if (entity == null)
            throw new NotFoundException("Parent not found.");
    }

    private Guid RequireUserId() =>
        currentUser.UserId ?? throw new UnauthorizedException("Invalid token.");

    private static NurseAssignmentResponse ToResponse(
        NurseAssignment a, string elderlyName, string nurseName, string? nursePhone)
    {
        var recurringDays = string.IsNullOrWhiteSpace(a.RecurringDays)
            ? []
            : a.RecurringDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        return new NurseAssignmentResponse(
            a.Id,
            a.ElderlyId,
            elderlyName,
            a.NurseId,
            nurseName,
            nursePhone,
            a.StartDate,
            a.EndDate,
            a.VisitFrequencyPerWeek,
            recurringDays,
            a.Notes,
            a.IsActive,
            a.CreatedAt);
    }
}
