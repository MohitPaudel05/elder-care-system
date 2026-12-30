using ElderCare.Application.Common.Exceptions;
using ElderCare.Domain.Entities;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class ConcurrentWriteTests
{
    [IsolatedPostgresFact]
    public async Task CompetingApiWritesRespectParentAndAccountLimits()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var nurse = await env.Account("Nurse");
        var owner = await env.Account("Family");
        var parent = new Elderly { FullName = "Test", Address = "Test" };
        parent.EmergencyContacts.Add(new EmergencyContact { Name = "First" });
        env.Db.ElderlyProfiles.Add(parent);
        await env.Db.SaveChangesAsync();

        async Task<bool> Save(Func<AppDbContext, Task> prepare)
        {
            await using var scope = env.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await prepare(db);
            try
            {
                await db.SaveChangesAsync();
                return true;
            }
            catch (ConflictException) { return false; }
        }

        async Task AddContact(AppDbContext db) =>
            await db.EmergencyContacts.AddAsync(new EmergencyContact { ElderlyId = parent.Id, Name = "Next" });
        async Task AddAssignment(AppDbContext db) =>
            await db.NurseAssignments.AddAsync(new NurseAssignment { ElderlyId = parent.Id, NurseId = nurse,
                StartDate = new DateOnly(2026, 1, 1), RecurringDays = "Monday" });
        async Task SetPhone(AppDbContext db, Guid id) =>
            (await db.Users.SingleAsync(u => u.Id == id)).PhoneNumber = "+9779800000000";

        (await Task.WhenAll(Save(AddContact), Save(AddContact))).Count(ok => ok).ShouldBe(1);
        (await Task.WhenAll(Save(AddAssignment), Save(AddAssignment))).Count(ok => ok).ShouldBe(1);
        (await Task.WhenAll(Save(db => SetPhone(db, nurse)), Save(db => SetPhone(db, owner))))
            .Count(ok => ok).ShouldBe(1);
        (await env.Db.EmergencyContacts.CountAsync()).ShouldBe(2);
        (await env.Db.NurseAssignments.CountAsync()).ShouldBe(1);
        (await env.Db.Users.CountAsync(u => u.PhoneNumber != null)).ShouldBe(1);
    }
}
