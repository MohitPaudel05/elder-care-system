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
    private readonly TimeProvider _timeProvider = TimeProvider.System;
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
        _assignments.HasActiveAssignmentAsync(elderlyId, nurseId).Returns(true);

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
        _assignments.HasActiveAssignmentAsync(elderlyId, nurseId).Returns(false);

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
}
