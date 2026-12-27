using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.Visits;
using ElderCare.Application.Features.Users;
using ElderCare.Application.Interfaces.External;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using FluentValidation;

namespace ElderCare.Application.Services;

public class VisitService(
    IVisitRepository visits,
    IElderlyRepository elderly,
    INurseAssignmentRepository assignments,
    IUserManagementService userManagement,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IEmailNotificationService emailService,
    IValidator<CompleteVisitRequest> completeValidator,
    IValidator<CreateAdHocVisitRequest> adHocValidator,
    IValidator<CancelVisitRequest> cancelValidator) : IVisitService
{
    public async Task<VisitResponse> CompleteVisitAsync(
        Guid visitId, CompleteVisitRequest request, CancellationToken ct = default)
    {
        var nurseId = RequireUserId();
        if (currentUser.Role != Roles.Nurse)
            throw new ForbiddenException("Only visiting nurses can record and complete visits.");

        await completeValidator.ValidateAndThrowAsync(request, ct);

        var visit = await visits.GetByIdAsync(visitId, ct)
            ?? throw new NotFoundException("Visit not found.");

        if (visit.NurseId != nurseId)
            throw new ForbiddenException("You are not assigned to complete this visit.");

        if (visit.Status == VisitStatus.Scheduled && !await assignments.CanManageVisitAsync(visit, ct))
            throw new ForbiddenException("A current assignment covering the scheduled visit is required.");

        var now = timeProvider.GetUtcNow();
        var visitedAt = request.VisitedAt?.ToUniversalTime() ?? now;
        if (visitedAt > now)
            throw new FluentValidation.ValidationException("Visit time cannot be in the future.");

        var completed = visit.TryComplete(
            visitedAt,
            string.IsNullOrWhiteSpace(request.GeneralCondition) ? null : request.GeneralCondition.Trim(),
            string.IsNullOrWhiteSpace(request.Observations) ? null : request.Observations.Trim(),
            request.RequiresAttention,
            string.IsNullOrWhiteSpace(request.AttentionDetails) ? null : request.AttentionDetails.Trim(),
            MapVitals(request.Vitals, visit.ElderlyId, visitedAt));
        if (!completed)
            throw new ConflictException("Only scheduled visits can be completed.");

        await unitOfWork.SaveChangesAsync(ct);

        var parent = await elderly.GetByIdAsync(visit.ElderlyId, ct);
        var nurseUser = await userManagement.GetAsync(visit.NurseId, ct);
        var response = ToResponse(visit, parent?.FullName ?? "Unknown", nurseUser.FullName);

        if (visit.RequiresAttention)
            await NotifyAfterSaveAsync(visit.ElderlyId, ct);

        return response;
    }

    public async Task<VisitResponse> CreateAdHocVisitAsync(
        CreateAdHocVisitRequest request, CancellationToken ct = default)
    {
        var nurseId = RequireUserId();
        if (currentUser.Role != Roles.Nurse)
            throw new ForbiddenException("Only visiting nurses can record ad-hoc visits.");

        await adHocValidator.ValidateAndThrowAsync(request, ct);

        var now = timeProvider.GetUtcNow();
        var visitDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(request.VisitedAt, timeProvider.LocalTimeZone).DateTime);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeProvider.LocalTimeZone).DateTime);
        if (request.VisitedAt > now)
            throw new FluentValidation.ValidationException("Visit time cannot be in the future.");
        if (!await assignments.CoversVisitAsync(request.ElderlyId, nurseId, visitDate, today, ct))
            throw new NotFoundException("Parent not found.");

        var parent = await elderly.GetByIdAsync(request.ElderlyId, ct)
            ?? throw new NotFoundException("Parent profile not found.");

        var visit = new Visit
        {
            ElderlyId = request.ElderlyId,
            NurseId = nurseId,
            ScheduledDate = visitDate,
            Status = VisitStatus.Completed,
            VisitedAt = request.VisitedAt.ToUniversalTime(),
            GeneralCondition = string.IsNullOrWhiteSpace(request.GeneralCondition) ? null : request.GeneralCondition.Trim(),
            Observations = string.IsNullOrWhiteSpace(request.Observations) ? null : request.Observations.Trim(),
            RequiresAttention = request.RequiresAttention,
            AttentionDetails = string.IsNullOrWhiteSpace(request.AttentionDetails) ? null : request.AttentionDetails.Trim()
        };

        if (request.Vitals != null)
        {
            visit.Vitals = MapVitals(request.Vitals, request.ElderlyId, request.VisitedAt.ToUniversalTime());
        }

        visits.Add(visit);
        await unitOfWork.SaveChangesAsync(ct);

        var nurseUser = await userManagement.GetAsync(nurseId, ct);
        var response = ToResponse(visit, parent.FullName, nurseUser.FullName);

        if (visit.RequiresAttention)
            await NotifyAfterSaveAsync(visit.ElderlyId, ct);

        return response;
    }

    public async Task CancelVisitAsync(
        Guid visitId, CancelVisitRequest request, CancellationToken ct = default)
    {
        var userId = RequireUserId();
        await cancelValidator.ValidateAndThrowAsync(request, ct);

        var visit = await visits.GetByIdAsync(visitId, ct)
            ?? throw new NotFoundException("Visit not found.");

        if (currentUser.Role == Roles.Nurse && visit.NurseId != userId)
            throw new ForbiddenException("You cannot cancel a visit assigned to another nurse.");

        if (currentUser.Role != Roles.Nurse && currentUser.Role != Roles.Admin)
            throw new ForbiddenException("Only nurses or administrators can cancel visits.");

        if (currentUser.Role == Roles.Nurse && visit.Status == VisitStatus.Scheduled &&
            !await assignments.CanManageVisitAsync(visit, ct))
            throw new ForbiddenException("A current assignment covering the scheduled visit is required.");

        if (!visit.TryCancel(request.Reason.Trim()))
            throw new ConflictException("Only scheduled visits can be cancelled.");

        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<VisitResponse> GetByIdAsync(Guid visitId, CancellationToken ct = default)
    {
        var visit = await visits.GetByIdAsync(visitId, ct)
            ?? throw new NotFoundException("Visit not found.");

        await EnsureAccessToElderlyAsync(visit.ElderlyId, ct);

        var parent = await elderly.GetByIdAsync(visit.ElderlyId, ct);
        var nurseUser = await userManagement.GetAsync(visit.NurseId, ct);

        return ToResponse(visit, parent?.FullName ?? "Unknown", nurseUser.FullName);
    }

    public async Task<List<VisitResponse>> ListNurseVisitsAsync(
        VisitStatus? status = null, DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken ct = default)
    {
        var nurseId = RequireUserId();
        if (currentUser.Role != Roles.Nurse)
            throw new ForbiddenException("Only visiting nurses can view this schedule.");

        var nurseUser = await userManagement.GetAsync(nurseId, ct);
        var list = await visits.ListByNurseAsync(nurseId, status, fromDate, toDate, ct);

        var responses = new List<VisitResponse>();
        foreach (var v in list)
        {
            var parent = await elderly.GetByIdAsync(v.ElderlyId, ct);
            responses.Add(ToResponse(v, parent?.FullName ?? "Unknown", nurseUser.FullName));
        }

        return responses;
    }

    public async Task<List<VisitResponse>> ListElderlyVisitsAsync(
        Guid elderlyId, VisitStatus? status = null, CancellationToken ct = default)
    {
        await EnsureAccessToElderlyAsync(elderlyId, ct);

        var parent = await elderly.GetByIdAsync(elderlyId, ct);
        var list = await visits.ListByElderlyAsync(elderlyId, status, ct);

        var responses = new List<VisitResponse>();
        foreach (var v in list)
        {
            var nurseUser = await userManagement.GetAsync(v.NurseId, ct);
            responses.Add(ToResponse(v, parent?.FullName ?? "Unknown", nurseUser.FullName));
        }

        return responses;
    }

    public async Task<VisitResponse?> GetLatestCompletedVisitAsync(Guid elderlyId, CancellationToken ct = default)
    {
        await EnsureAccessToElderlyAsync(elderlyId, ct);

        var visit = await visits.GetLatestCompletedForElderlyAsync(elderlyId, ct);
        if (visit == null)
            return null;

        var parent = await elderly.GetByIdAsync(elderlyId, ct);
        var nurseUser = await userManagement.GetAsync(visit.NurseId, ct);

        return ToResponse(visit, parent?.FullName ?? "Unknown", nurseUser.FullName);
    }

    public async Task<List<VitalsHistoryPointResponse>> GetVitalsHistoryAsync(
        Guid elderlyId, int count = 30, CancellationToken ct = default)
    {
        await EnsureAccessToElderlyAsync(elderlyId, ct);

        count = Math.Clamp(count, 1, 100);
        var vitalsList = await visits.GetVitalsHistoryForElderlyAsync(elderlyId, count, ct);

        return vitalsList.Select(v => new VitalsHistoryPointResponse(
            v.RecordedAt,
            v.SystolicBp,
            v.DiastolicBp,
            v.BloodSugar,
            v.BloodSugarContext?.ToString(),
            v.HeartRate,
            v.TemperatureCelsius,
            v.SpO2,
            v.WeightKg)).ToList();
    }

    private async Task NotifyAfterSaveAsync(Guid elderlyId, CancellationToken ct)
    {
        try
        {
            await emailService.SendAttentionAlertAsync(elderlyId, ct);
        }
        catch (Exception)
        {
            // The visit is committed. Provider exceptions may contain recipient or clinical data.
            System.Diagnostics.Trace.TraceWarning("Email notification failed after saving the visit.");
        }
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

    private static HealthVitals? MapVitals(HealthVitalsDto? dto, Guid elderlyId, DateTimeOffset recordedAt)
    {
        if (dto == null)
            return null;

        BloodSugarContext? sugarContext = null;
        if (!string.IsNullOrWhiteSpace(dto.BloodSugarContext) &&
            Enum.TryParse<BloodSugarContext>(dto.BloodSugarContext, true, out var parsed))
        {
            sugarContext = parsed;
        }

        return new HealthVitals
        {
            ElderlyId = elderlyId,
            SystolicBp = dto.SystolicBp,
            DiastolicBp = dto.DiastolicBp,
            BloodSugar = dto.BloodSugar,
            BloodSugarContext = sugarContext,
            HeartRate = dto.HeartRate,
            TemperatureCelsius = dto.TemperatureCelsius,
            SpO2 = dto.SpO2,
            WeightKg = dto.WeightKg,
            RecordedAt = recordedAt
        };
    }

    private static VisitResponse ToResponse(Visit v, string elderlyName, string nurseName)
    {
        HealthVitalsResponse? vitalsResponse = null;
        if (v.Vitals != null)
        {
            vitalsResponse = new HealthVitalsResponse(
                v.Vitals.Id,
                v.Vitals.VisitId,
                v.Vitals.ElderlyId,
                v.Vitals.SystolicBp,
                v.Vitals.DiastolicBp,
                v.Vitals.BloodSugar,
                v.Vitals.BloodSugarContext?.ToString(),
                v.Vitals.HeartRate,
                v.Vitals.TemperatureCelsius,
                v.Vitals.SpO2,
                v.Vitals.WeightKg,
                v.Vitals.RecordedAt);
        }

        return new VisitResponse(
            v.Id,
            v.ElderlyId,
            elderlyName,
            v.NurseId,
            nurseName,
            v.AssignmentId,
            v.ScheduledDate,
            v.VisitedAt,
            v.Status.ToString(),
            v.GeneralCondition,
            v.Observations,
            v.RequiresAttention,
            v.AttentionDetails,
            vitalsResponse,
            v.CreatedAt);
    }
}
