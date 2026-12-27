using ElderCare.Application.Common.Abstractions;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.NurseAssignments;
using ElderCare.Application.Features.Users;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Services;
using ElderCare.Domain.Entities;
using NSubstitute;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class NurseAssignmentServiceTests
{
    private readonly INurseAssignmentRepository _assignments = Substitute.For<INurseAssignmentRepository>();
    private readonly IElderlyRepository _elderly = Substitute.For<IElderlyRepository>();
    private readonly IUserManagementService _userManagement = Substitute.For<IUserManagementService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private sealed class TestClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    }

    private readonly TimeProvider _timeProvider = new TestClock();
    private readonly CreateNurseAssignmentRequestValidator _createValidator = new();
    private readonly UpdateNurseAssignmentRequestValidator _updateValidator = new();

    private NurseAssignmentService CreateService() =>
        new(
            _assignments,
            _elderly,
            _userManagement,
            _unitOfWork,
            _currentUser,
            _timeProvider,
            _createValidator,
            _updateValidator);

    [Fact]
    public async Task AssignNurse_WhenNotAdmin_ThrowsForbiddenException()
    {
        _currentUser.Role.Returns(Roles.Family);
        var service = CreateService();

        var request = new CreateNurseAssignmentRequest(
            Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 1), null, 2, ["Sunday", "Thursday"], null);

        await Should.ThrowAsync<ForbiddenException>(() => service.AssignNurseAsync(request));
    }

    [Fact]
    public async Task AssignNurse_WhenUserIsNotNurse_ThrowsConflictException()
    {
        _currentUser.Role.Returns(Roles.Admin);
        var nurseId = Guid.NewGuid();
        var elderlyId = Guid.NewGuid();

        _elderly.GetByIdAsync(elderlyId).Returns(new Elderly { Id = elderlyId, FullName = "Ram Sharma" });
        _userManagement.GetAsync(nurseId).Returns(new UserResponse(
            nurseId, "John Doe", "john@example.com", null, Roles.Family, true, DateTimeOffset.UtcNow));

        var service = CreateService();
        var request = new CreateNurseAssignmentRequest(
            elderlyId, nurseId, new DateOnly(2026, 12, 1), null, 2, ["Sunday", "Thursday"], null);

        var ex = await Should.ThrowAsync<ConflictException>(() => service.AssignNurseAsync(request));
        ex.Message.ShouldContain("Nurse role");
    }

    [Fact]
    public async Task AssignNurse_WhenAlreadyAssigned_ThrowsConflictException()
    {
        _currentUser.Role.Returns(Roles.Admin);
        var nurseId = Guid.NewGuid();
        var elderlyId = Guid.NewGuid();

        _elderly.GetByIdAsync(elderlyId).Returns(new Elderly { Id = elderlyId, FullName = "Ram Sharma" });
        _userManagement.GetAsync(nurseId).Returns(new UserResponse(
            nurseId, "Nurse Sita", "sita@example.com", "9800000000", Roles.Nurse, true, DateTimeOffset.UtcNow));
        _assignments.HasOverlapAsync(elderlyId, nurseId, new DateOnly(2026, 12, 1), null, null).Returns(true);

        var service = CreateService();
        var request = new CreateNurseAssignmentRequest(
            elderlyId, nurseId, new DateOnly(2026, 12, 1), null, 2, ["Sunday", "Thursday"], null);

        var ex = await Should.ThrowAsync<ConflictException>(() => service.AssignNurseAsync(request));
        ex.Message.ShouldContain("already actively assigned");
    }

    [Fact]
    public async Task AssignNurse_WhenValid_AddsAssignmentAndSaves()
    {
        _currentUser.Role.Returns(Roles.Admin);
        var nurseId = Guid.NewGuid();
        var elderlyId = Guid.NewGuid();

        _elderly.GetByIdAsync(elderlyId).Returns(new Elderly { Id = elderlyId, FullName = "Ram Sharma" });
        _userManagement.GetAsync(nurseId).Returns(new UserResponse(
            nurseId, "Nurse Sita", "sita@example.com", "9800000000", Roles.Nurse, true, DateTimeOffset.UtcNow));
        _assignments.HasOverlapAsync(elderlyId, nurseId, new DateOnly(2026, 12, 1), null, null).Returns(false);

        var service = CreateService();
        var request = new CreateNurseAssignmentRequest(
            elderlyId, nurseId, new DateOnly(2026, 12, 1), null, 2, ["Sunday", "Thursday"], "Check BP weekly");

        var response = await service.AssignNurseAsync(request);

        response.ElderlyId.ShouldBe(elderlyId);
        response.NurseId.ShouldBe(nurseId);
        response.ElderlyName.ShouldBe("Ram Sharma");
        response.NurseName.ShouldBe("Nurse Sita");
        response.RecurringDays.ShouldBe(["Sunday", "Thursday"]);
        response.IsActive.ShouldBeTrue();

        _assignments.Received(1).Add(Arg.Is<NurseAssignment>(a =>
            a.ElderlyId == elderlyId && a.NurseId == nurseId && a.IsActive));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EndAssignment_SetsInactiveAndEndDate()
    {
        _currentUser.Role.Returns(Roles.Admin);
        var assignmentId = Guid.NewGuid();
        var assignment = new NurseAssignment
        {
            Id = assignmentId,
            ElderlyId = Guid.NewGuid(),
            NurseId = Guid.NewGuid(),
            StartDate = new DateOnly(2026, 1, 1),
            IsActive = true
        };

        _assignments.GetByIdAsync(assignmentId).Returns(assignment);

        var service = CreateService();
        await service.EndAssignmentAsync(assignmentId);

        assignment.IsActive.ShouldBeFalse();
        assignment.EndDate.ShouldNotBeNull();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private NurseAssignment ExistingAssignment(bool active = true, bool nurseActive = true)
    {
        _currentUser.Role.Returns(Roles.Admin);
        var assignment = new NurseAssignment
        {
            ElderlyId = Guid.NewGuid(), NurseId = Guid.NewGuid(), StartDate = new(2026, 12, 1),
            EndDate = new(2026, 12, 31), RecurringDays = "Sunday", IsActive = active
        };
        _assignments.GetByIdAsync(assignment.Id).Returns(assignment);
        _userManagement.GetAsync(assignment.NurseId).Returns(new UserResponse(
            assignment.NurseId, "Test Nurse", "nurse@example.com", null, Roles.Nurse, nurseActive, _timeProvider.GetUtcNow()));
        return assignment;
    }

    [Fact]
    public async Task Patch_ChecksStoredFrequencyAndDaysBeforeMutation()
    {
        var a = ExistingAssignment();
        var service = CreateService();
        await Should.ThrowAsync<FluentValidation.ValidationException>(() =>
            service.UpdateAssignmentAsync(a.Id, new(null, 2, null, null, null)));
        await Should.ThrowAsync<FluentValidation.ValidationException>(() =>
            service.UpdateAssignmentAsync(a.Id, new(null, null, ["Sunday", "Monday"], null, null)));
        a.VisitFrequencyPerWeek.ShouldBe(1);
        a.RecurringDays.ShouldBe("Sunday");
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
        await service.UpdateAssignmentAsync(a.Id, new(null, 2, ["Sunday", " Monday "], null, null));
        a.RecurringDays.ShouldBe("Sunday,Monday");
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public async Task Reactivation_ChecksEligibility(bool nurseActive, bool overlap, bool expired)
    {
        var a = ExistingAssignment(false, nurseActive);
        if (expired) a.EndDate = new DateOnly(2026, 12, 14);
        _assignments.HasOverlapAsync(a.ElderlyId, a.NurseId, a.StartDate, a.EndDate, a.Id).Returns(overlap);
        await Should.ThrowAsync<ConflictException>(() =>
            CreateService().UpdateAssignmentAsync(a.Id, new(null, null, null, null, true)));
        a.IsActive.ShouldBeFalse();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Reactivation_AllowsEligibleNurseAndExcludesSelf()
    {
        var a = ExistingAssignment(false);
        await CreateService().UpdateAssignmentAsync(a.Id, new(null, null, null, null, true));
        a.IsActive.ShouldBeTrue();
        await _assignments.Received(1).HasOverlapAsync(a.ElderlyId, a.NurseId, a.StartDate, a.EndDate, a.Id);
    }

    [Fact]
    public async Task EndAssignment_RejectsFutureStart()
    {
        var a = ExistingAssignment();
        a.StartDate = new(2026, 12, 16);
        await Should.ThrowAsync<ConflictException>(() => CreateService().EndAssignmentAsync(a.Id));
        a.IsActive.ShouldBeTrue();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public void EffectiveDates_AreInclusiveAndRequireEnabledAssignment()
    {
        var a = ExistingAssignment();
        bool Effective(DateOnly date) => NurseAssignment.EffectiveOn(date).Compile()(a);
        Effective(a.StartDate.AddDays(-1)).ShouldBeFalse();
        Effective(a.StartDate).ShouldBeTrue();
        var end = a.EndDate!.Value;
        Effective(end).ShouldBeTrue();
        Effective(end.AddDays(1)).ShouldBeFalse();
        a.EndDate = null;
        Effective(end.AddDays(1)).ShouldBeTrue();
        a.IsActive = false;
        Effective(end).ShouldBeFalse();
    }

    [Fact]
    public void Overlap_RejectsSharedBoundaryButAllowsSeparatePeriods()
    {
        var a = ExistingAssignment();
        var end = a.EndDate!.Value;
        bool Overlaps(DateOnly start, Guid? exclude = null) =>
            NurseAssignment.Overlaps(a.ElderlyId, a.NurseId, start, null, exclude).Compile()(a);
        Overlaps(end).ShouldBeTrue();
        Overlaps(end.AddDays(1)).ShouldBeFalse();
        Overlaps(end, a.Id).ShouldBeFalse();
        a.IsActive = false;
        Overlaps(end).ShouldBeFalse();
    }
}
