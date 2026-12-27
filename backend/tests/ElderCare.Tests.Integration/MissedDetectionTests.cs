using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class MissedDetectionTests
{
    [IsolatedPostgresFact]
    public async Task MissedDetection()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var nurse = await env.Account("Nurse");
        var parent = new Elderly { FullName = "Test Parent", Address = "Test" };
        var assignment = new NurseAssignment { Elderly = parent, NurseId = nurse, StartDate = new(2020, 1, 1) };
        db.NurseAssignments.Add(assignment);
        foreach (var state in Enum.GetValues<VisitStatus>())
            parent.Visits.Add(new Visit { NurseId = nurse, AssignmentId = assignment.Id,
                ScheduledDate = new(2025, 1, 1), Status = state });
        parent.Visits.Add(new Visit { NurseId = nurse, AssignmentId = assignment.Id,
            ScheduledDate = new(2099, 1, 1) });
        await db.SaveChangesAsync();
        var detector = env.Services.GetRequiredService<MissedVisitDetector>();
        (await detector.DetectAsync()).ShouldBe(1);
        (await detector.DetectAsync()).ShouldBe(0);
        (await db.Visits.CountAsync(v => v.Status == VisitStatus.Missed)).ShouldBe(2);
        (await db.Visits.CountAsync(v => v.Status == VisitStatus.Scheduled)).ShouldBe(1);
    }
}
