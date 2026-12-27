using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using NSubstitute;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class VisitSchedulerServiceTests
{
    private sealed class Clock : TimeProvider
    {
        // Sunday in UTC, Monday in Nepal.
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 27, 19, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.FindSystemTimeZoneById("Asia/Kathmandu");
    }

    private static readonly DateOnly Monday = new(2026, 12, 28);
    private readonly INurseAssignmentRepository _assignments = Substitute.For<INurseAssignmentRepository>();
    private readonly IVisitRepository _visits = Substitute.For<IVisitRepository>();
    private readonly IUnitOfWork _work = Substitute.For<IUnitOfWork>();
    private readonly List<Visit> _rows = [];
    private readonly NurseAssignment _assignment = new()
    {
        ElderlyId = Guid.NewGuid(), NurseId = Guid.NewGuid(), StartDate = Monday,
        RecurringDays = "Monday, Thursday", VisitFrequencyPerWeek = 2
    };

    private VisitSchedulerService Create(params NurseAssignment[] assignments)
    {
        _assignments.ListSchedulableAsync(Monday, Monday.AddDays(13)).Returns(assignments.ToList());
        _visits.ListSchedulingWindowAsync(Monday, Monday.AddDays(13)).Returns(_rows);
        _visits.When(v => v.AddRange(Arg.Any<IEnumerable<Visit>>()))
            .Do(call => _rows.AddRange(call.Arg<IEnumerable<Visit>>()));
        return new VisitSchedulerService(_assignments, _visits, _work, new Clock());
    }

    private Visit Existing(VisitStatus status) => new()
    {
        AssignmentId = _assignment.Id, NurseId = _assignment.NurseId, ElderlyId = _assignment.ElderlyId,
        ScheduledDate = Monday, Status = status
    };

    [Fact]
    public async Task LocalTwoWeekWindow_IsExactAndRepeatable()
    {
        var scheduler = Create(_assignment);
        (await scheduler.GenerateRecurringVisitsAsync()).ShouldBe(4);
        _rows.Select(v => v.ScheduledDate).Order().ShouldBe(new[] { Monday, Monday.AddDays(3), Monday.AddDays(7), Monday.AddDays(10) });
        _rows.All(v => v.AssignmentId == _assignment.Id && v.NurseId == _assignment.NurseId &&
            v.ElderlyId == _assignment.ElderlyId && v.Status == VisitStatus.Scheduled).ShouldBeTrue();
        (await scheduler.GenerateRecurringVisitsAsync()).ShouldBe(0);
        await _work.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task IncludesBothAssignmentBoundaries()
    {
        _assignment.StartDate = Monday.AddDays(3);
        _assignment.EndDate = Monday.AddDays(7);
        (await Create(_assignment).GenerateRecurringVisitsAsync()).ShouldBe(2);
        _rows.Select(v => v.ScheduledDate).Order().ShouldBe(new[] { Monday.AddDays(3), Monday.AddDays(7) });
    }

    [Theory]
    [InlineData(VisitStatus.Completed)]
    [InlineData(VisitStatus.Cancelled)]
    [InlineData(VisitStatus.Missed)]
    public async Task RecordedOutcome_IsNeverRecreated(VisitStatus status)
    {
        _rows.Add(Existing(status));
        (await Create(_assignment).GenerateRecurringVisitsAsync()).ShouldBe(3);
        _rows.Single(v => v.ScheduledDate == Monday).Status.ShouldBe(status);
    }

    [Fact]
    public async Task WeekdayChange_CancelsObsoleteVisitAndSchedulesNewDays()
    {
        var visit = Existing(VisitStatus.Scheduled);
        _rows.Add(visit);
        _assignment.RecurringDays = "Friday";
        _assignment.VisitFrequencyPerWeek = 1;
        (await Create(_assignment).GenerateRecurringVisitsAsync()).ShouldBe(2);
        visit.Status.ShouldBe(VisitStatus.Cancelled);
        _rows.Count(v => v.ScheduledDate.DayOfWeek == DayOfWeek.Friday).ShouldBe(2);
    }

    [Fact]
    public async Task DisabledAssignment_CancelsOnlyOutstandingAssignedVisits()
    {
        _rows.Add(Existing(VisitStatus.Scheduled));
        _rows.Add(Existing(VisitStatus.Completed));
        _rows.Add(new Visit { ScheduledDate = Monday });
        (await Create().GenerateRecurringVisitsAsync()).ShouldBe(0);
        _rows[0].Status.ShouldBe(VisitStatus.Cancelled);
        _rows[1].Status.ShouldBe(VisitStatus.Completed);
        _rows[2].Status.ShouldBe(VisitStatus.Scheduled);
        await _work.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task InvalidLegacySchedule_DoesNotCancelExistingVisits()
    {
        _assignment.RecurringDays = "Monday,Monday";
        _rows.Add(Existing(VisitStatus.Scheduled));
        (await Create(_assignment).GenerateRecurringVisitsAsync()).ShouldBe(0);
        _rows[0].Status.ShouldBe(VisitStatus.Scheduled);
        _work.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task OverlappingLegacyAssignments_DoNotDuplicateNurseParentDay()
    {
        var second = new NurseAssignment
        {
            NurseId = _assignment.NurseId, ElderlyId = _assignment.ElderlyId, StartDate = Monday,
            RecurringDays = "Monday"
        };
        (await Create(_assignment, second).GenerateRecurringVisitsAsync()).ShouldBe(4);
    }
}
