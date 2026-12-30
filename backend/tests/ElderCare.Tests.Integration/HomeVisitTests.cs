using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class HomeVisitTests
{
    [IsolatedPostgresFact]
    public async Task OnlyCurrentNurseGetsHomeDetailsAndPrivateDirectoryFieldsStayRestricted()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var nurse = await env.Account("Nurse");
        var other = await env.Account("Nurse");
        var parent = new Elderly { FullName = "Test Parent", Address = "Test Home", Allergies = "Test" };
        parent.EmergencyContacts.Add(new EmergencyContact
            { Name = "Test", PhoneNumber = "+9779800000000", Relationship = "Child", Priority = 1 });
        var today = DateOnly.FromDateTime(env.Services.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
        var assignment = new NurseAssignment { NurseId = nurse, Elderly = parent, StartDate = today, RecurringDays = "Sunday" };
        db.NurseAssignments.Add(assignment);
        db.NurseProfiles.Add(new NurseProfile { UserId = nurse, LicenseNumber = "Test123",
            Qualification = "Nursing", ServiceArea = "Test Area", Bio = "Private" });
        await db.SaveChangesAsync();
        var service = env.Services.GetRequiredService<INurseAssignmentService>();
        var directory = env.Services.GetRequiredService<INurseProfileService>();
        env.Role = "Nurse";
        env.UserId = other;
        await Should.ThrowAsync<NotFoundException>(() => service.GetHomeVisitAsync(parent.Id, default));
        (await directory.GetByUserIdAsync(nurse)).LicenseNumber.ShouldBeNull();
        env.UserId = nurse;
        var details = await service.GetHomeVisitAsync(parent.Id, default);
        details.Address.ShouldBe(parent.Address);
        details.EmergencyContacts.Single().Name.ShouldBe("Test");
        (await directory.GetByUserIdAsync(nurse)).LicenseNumber.ShouldBe("Test123");
        assignment.EndAssignment(today);
        await db.SaveChangesAsync();
        await Should.ThrowAsync<NotFoundException>(() => service.GetHomeVisitAsync(parent.Id, default));
        env.Role = "Family";
        env.UserId = await env.Account("Family");
        await Should.ThrowAsync<ForbiddenException>(() => service.GetHomeVisitAsync(parent.Id, default));
        var entry = (await directory.ListNursesAsync()).Single();
        entry.Email.ShouldBeNull();
        entry.PhoneNumber.ShouldBeNull();
        entry.LicenseNumber.ShouldBeNull();
        entry.Bio.ShouldBeNull();
    }
}
