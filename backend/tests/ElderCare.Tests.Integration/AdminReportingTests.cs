using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class AdminReportingTests
{
    [IsolatedPostgresFact]
    public async Task AdminReporting()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var admin = await env.Account("Admin");
        var nurse = await env.Account("Nurse");
        var date = DateOnly.FromDateTime(env.Services.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
        var parent = new Elderly { FullName = "Test Parent", Address = "Test" };
        parent.Visits.Add(new Visit { NurseId = nurse, ScheduledDate = date, Status = VisitStatus.Missed });
        parent.Visits.Add(new Visit { NurseId = nurse, ScheduledDate = date.AddDays(-1), Status = VisitStatus.Completed });
        db.NurseAssignments.Add(new NurseAssignment { NurseId = nurse, Elderly = parent, StartDate = date });
        await db.SaveChangesAsync();
        await env.Services.GetRequiredService<NotificationProcessor>().QueueAsync(default);
        var reports = env.Services.GetRequiredService<IAdminReports>();
        env.UserId = nurse;
        env.Role = "Nurse";
        await Should.ThrowAsync<ForbiddenException>(() => reports.Visits(date, date, null, default));
        env.UserId = admin;
        env.Role = "Admin";
        await Should.ThrowAsync<FluentValidation.ValidationException>(() =>
            reports.Visits(date, date.AddDays(-1), null, default));
        (await reports.Visits(date, date, nurse, default)).ShouldBe(new VisitCounts(1, 0, 0, 0, 1, 0));
        (await reports.Visits(date, date, admin, default)).Total.ShouldBe(0);
        (await reports.Assignments(date, date, nurse, default)).Current.ShouldBe(1);
        (await reports.Missed(date, date, null, 1, 20, default)).TotalCount.ShouldBe(1);
        (await reports.Log(date, date, "Email", "Pending", 1, 20, default)).TotalCount.ShouldBe(1);
    }
}
