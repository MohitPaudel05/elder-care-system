using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Services;
using ElderCare.Domain.Entities;
using NSubstitute;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class VisitSchedulerServiceTests
{
    private readonly INurseAssignmentRepository _assignments = Substitute.For<INurseAssignmentRepository>();
    private readonly IVisitRepository _visits = Substitute.For<IVisitRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly TimeProvider _timeProvider = TimeProvider.System;

    [Fact]
    public async Task GenerateRecurringVisits_CreatesVisitsOnMatchingDays()
    {
        var elderlyId = Guid.NewGuid();
        var nurseId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();

        var assignment = new NurseAssignment
        {
            Id = assignmentId,
            ElderlyId = elderlyId,
            NurseId = nurseId,
            StartDate = new DateOnly(2026, 1, 1),
            RecurringDays = "Sunday,Thursday",
            IsActive = true
        };

        _assignments.ListAllAsync(onlyActive: true).Returns([assignment]);
        _visits.ExistsScheduledVisitAsync(elderlyId, nurseId, Arg.Any<DateOnly>()).Returns(false);

        var service = new VisitSchedulerService(_assignments, _visits, _unitOfWork, _timeProvider);

        var count = await service.GenerateRecurringVisitsAsync(weeksAhead: 2);

        count.ShouldBeGreaterThan(0);
        _visits.Received(1).AddRange(Arg.Is<IEnumerable<Visit>>(v => v.All(x => x.ElderlyId == elderlyId && x.NurseId == nurseId)));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
