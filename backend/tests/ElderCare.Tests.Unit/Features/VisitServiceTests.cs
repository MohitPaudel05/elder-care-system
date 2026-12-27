using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Features.Users;
using ElderCare.Application.Features.Visits;
using ElderCare.Application.Interfaces.External;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using NSubstitute;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class VisitServiceTests
{
    private readonly IVisitRepository _visits = Substitute.For<IVisitRepository>();
    private readonly IElderlyRepository _elderly = Substitute.For<IElderlyRepository>();
    private readonly INurseAssignmentRepository _assignments = Substitute.For<INurseAssignmentRepository>();
    private readonly IUserManagementService _userManagement = Substitute.For<IUserManagementService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly IEmailNotificationService _emailService = Substitute.For<IEmailNotificationService>();
    private readonly CompleteVisitRequestValidator _completeValidator = new();
    private readonly CreateAdHocVisitRequestValidator _adHocValidator = new();
    private readonly CancelVisitRequestValidator _cancelValidator = new();

    private VisitService CreateService() =>
        new(
            _visits,
            _elderly,
            _assignments,
            _userManagement,
            _unitOfWork,
            _currentUser,
            _timeProvider,
            _emailService,
            _completeValidator,
            _adHocValidator,
            _cancelValidator);

    [Fact]
    public async Task AdHocVisit_WithoutCoveringAssignment_DoesNotReadParentOrSave()
    {
        var nurseId = Guid.NewGuid();
        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(nurseId);
        var request = new CreateAdHocVisitRequest(Guid.NewGuid(), DateTimeOffset.UtcNow.AddMinutes(-1),
            null, null, false, null, null);

        await Should.ThrowAsync<NotFoundException>(() => CreateService().CreateAdHocVisitAsync(request));

        await _elderly.DidNotReceive().GetByIdAsync(request.ElderlyId, Arg.Any<CancellationToken>());
        _visits.DidNotReceive().Add(Arg.Any<Visit>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AdHocVisit_WithCoveringAssignment_SavesForAuthenticatedNurse()
    {
        var nurseId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var time = DateTimeOffset.UtcNow.AddMinutes(-1);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, _timeProvider.LocalTimeZone).DateTime);
        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(nurseId);
        _assignments.CoversVisitAsync(parentId, nurseId, date, Arg.Any<DateOnly>()).Returns(true);
        _elderly.GetByIdAsync(parentId).Returns(new Elderly { Id = parentId, FullName = "Test Parent" });
        _userManagement.GetAsync(nurseId).Returns(new UserResponse(
            nurseId, "Test Nurse", "nurse@example.com", null, Roles.Nurse, true, time));
        var request = new CreateAdHocVisitRequest(parentId, time, null, null, false, null, null);

        var result = await CreateService().CreateAdHocVisitAsync(request);

        result.NurseId.ShouldBe(nurseId);
        result.ElderlyId.ShouldBe(parentId);
        result.Status.ShouldBe("Completed");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AdHocVisit_FutureTimestamp_IsRejected()
    {
        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var request = new CreateAdHocVisitRequest(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(1),
            null, null, false, null, null);

        await Should.ThrowAsync<FluentValidation.ValidationException>(() => CreateService().CreateAdHocVisitAsync(request));
        _visits.DidNotReceive().Add(Arg.Any<Visit>());
    }

    [Fact]
    public async Task CompleteVisit_WhenNotNurse_ThrowsForbiddenException()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());
        _currentUser.Role.Returns(Roles.Family);
        var service = CreateService();

        var request = new CompleteVisitRequest(
            VisitedAt: null, GeneralCondition: null, Observations: null, RequiresAttention: false, AttentionDetails: null, Vitals: null);

        await Should.ThrowAsync<ForbiddenException>(() => service.CompleteVisitAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task CompleteVisit_WhenDifferentNurse_ThrowsForbiddenException()
    {
        var nurseId = Guid.NewGuid();
        var anotherNurseId = Guid.NewGuid();
        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(nurseId);

        var visitId = Guid.NewGuid();
        var visit = new Visit
        {
            Id = visitId,
            ElderlyId = Guid.NewGuid(),
            NurseId = anotherNurseId,
            Status = VisitStatus.Scheduled
        };

        _visits.GetByIdAsync(visitId).Returns(visit);
        _assignments.CanManageVisitAsync(visit).Returns(true);

        var service = CreateService();
        var request = new CompleteVisitRequest(
            VisitedAt: null, GeneralCondition: null, Observations: null, RequiresAttention: false, AttentionDetails: null, Vitals: null);

        await Should.ThrowAsync<ForbiddenException>(() => service.CompleteVisitAsync(visitId, request));
    }

    [Fact]
    public async Task CompleteVisit_WhenValidWithAttention_DispatchesEmailAlert()
    {
        var nurseId = Guid.NewGuid();
        var elderlyId = Guid.NewGuid();
        var visitId = Guid.NewGuid();

        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(nurseId);

        var visit = new Visit
        {
            Id = visitId,
            ElderlyId = elderlyId,
            NurseId = nurseId,
            Status = VisitStatus.Scheduled
        };

        _visits.GetByIdAsync(visitId).Returns(visit);
        _assignments.CanManageVisitAsync(visit).Returns(true);
        _elderly.GetByIdAsync(elderlyId).Returns(new Elderly { Id = elderlyId, FullName = "Hari Prasad" });
        _userManagement.GetAsync(nurseId).Returns(new UserResponse(
            nurseId, "Nurse Maya", "maya@example.com", "9811111111", Roles.Nurse, true, DateTimeOffset.UtcNow));

        var service = CreateService();
        var vitals = new HealthVitalsDto(160, 100, 210, "PostPrandial", 88, 37.2m, 95, 70);
        var request = new CompleteVisitRequest(
            VisitedAt: DateTimeOffset.UtcNow,
            GeneralCondition: "High BP observed",
            Observations: "Patient feels dizzy",
            RequiresAttention: true,
            AttentionDetails: "Doctor consultation recommended immediately",
            Vitals: vitals);

        var response = await service.CompleteVisitAsync(visitId, request);

        response.Status.ShouldBe(VisitStatus.Completed.ToString());
        response.RequiresAttention.ShouldBeTrue();
        response.Vitals.ShouldNotBeNull();
        response.Vitals.SystolicBp.ShouldBe(160);
        response.Vitals.BloodSugar.ShouldBe(210);

        await _emailService.Received(1).SendAttentionAlertAsync(elderlyId, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ScheduledVisit_WithoutCurrentAssignment_CannotBeCompletedOrCancelled()
    {
        var visit = SetupNurseVisit();
        _assignments.CanManageVisitAsync(visit).Returns(false);
        var service = CreateService();
        await Should.ThrowAsync<ForbiddenException>(() => service.CompleteVisitAsync(
            visit.Id, new(null, null, null, false, null, null)));
        await Should.ThrowAsync<ForbiddenException>(() => service.CancelVisitAsync(visit.Id, new("Cancel")));
        visit.Status.ShouldBe(VisitStatus.Scheduled);
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task CompleteVisit_FutureTime_DoesNotChangeVisit()
    {
        var visit = SetupNurseVisit();
        var request = new CompleteVisitRequest(DateTimeOffset.UtcNow.AddDays(1), null, null, false, null, null);
        await Should.ThrowAsync<FluentValidation.ValidationException>(
            () => CreateService().CompleteVisitAsync(visit.Id, request));
        visit.Status.ShouldBe(VisitStatus.Scheduled);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(VisitStatus.Completed)]
    [InlineData(VisitStatus.Cancelled)]
    [InlineData(VisitStatus.Missed)]
    public async Task FinalVisit_CannotBeCompletedOrCancelled(VisitStatus status)
    {
        var visit = SetupNurseVisit();
        visit.Status = status;
        visit.Observations = "Original";
        var service = CreateService();
        var request = new CompleteVisitRequest(null, null, "Replacement", true, "Review", null);

        await Should.ThrowAsync<ConflictException>(() => service.CompleteVisitAsync(visit.Id, request));
        await Should.ThrowAsync<ConflictException>(() => service.CancelVisitAsync(visit.Id, new("Cancel")));

        visit.Status.ShouldBe(status);
        visit.Observations.ShouldBe("Original");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        _emailService.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NotificationFailure_PreservesCompletedResponse(bool adHoc)
    {
        var visit = SetupNurseVisit();
        _assignments.CoversVisitAsync(visit.ElderlyId, visit.NurseId, Arg.Any<DateOnly>(), Arg.Any<DateOnly>())
            .Returns(true);
        _emailService.SendAttentionAlertAsync(visit.ElderlyId, Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Delivery failed")));
        var service = CreateService();
        var time = DateTimeOffset.UtcNow.AddMinutes(-1);

        var result = adHoc
            ? await service.CreateAdHocVisitAsync(new(visit.ElderlyId, time, null, null, true, "Review", null))
            : await service.CompleteVisitAsync(visit.Id, new(time, null, null, true, "Review", null));

        result.Status.ShouldBe("Completed");
        result.RequiresAttention.ShouldBeTrue();
        Received.InOrder(() =>
        {
            _ = _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _ = _emailService.SendAttentionAlertAsync(visit.ElderlyId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task SaveConflict_PropagatesWithoutSendingAlert()
    {
        var visit = SetupNurseVisit();
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(new ConflictException("Concurrent update")));
        await Should.ThrowAsync<ConflictException>(() => CreateService().CompleteVisitAsync(
            visit.Id, new(null, null, null, true, "Review", null)));
        _emailService.ReceivedCalls().ShouldBeEmpty();
    }

    private Visit SetupNurseVisit()
    {
        var visit = new Visit { NurseId = Guid.NewGuid(), ElderlyId = Guid.NewGuid() };
        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(visit.NurseId);
        _visits.GetByIdAsync(visit.Id).Returns(visit);
        _assignments.CanManageVisitAsync(visit).Returns(true);
        _elderly.GetByIdAsync(visit.ElderlyId).Returns(new Elderly { Id = visit.ElderlyId, FullName = "Test Parent" });
        _userManagement.GetAsync(visit.NurseId).Returns(new UserResponse(
            visit.NurseId, "Test Nurse", "nurse@example.com", null, Roles.Nurse, true, DateTimeOffset.UtcNow));
        return visit;
    }

    [Fact]
    public async Task CancelVisit_UpdatesStatusAndReason()
    {
        var nurseId = Guid.NewGuid();
        var visitId = Guid.NewGuid();

        _currentUser.Role.Returns(Roles.Nurse);
        _currentUser.UserId.Returns(nurseId);

        var visit = new Visit
        {
            Id = visitId,
            ElderlyId = Guid.NewGuid(),
            NurseId = nurseId,
            Status = VisitStatus.Scheduled
        };

        _visits.GetByIdAsync(visitId).Returns(visit);
        _assignments.CanManageVisitAsync(visit).Returns(true);

        var service = CreateService();
        await service.CancelVisitAsync(visitId, new CancelVisitRequest("Family requested reschedule."));

        visit.Status.ShouldBe(VisitStatus.Cancelled);
        visit.Observations.ShouldNotBeNull();
        visit.Observations.ShouldContain("Family requested reschedule");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
