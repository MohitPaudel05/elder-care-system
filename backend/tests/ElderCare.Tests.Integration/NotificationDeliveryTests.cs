using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class NotificationDeliveryTests
{
    [IsolatedPostgresFact]
    public async Task NotificationDelivery()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var owner = await env.Account("Family");
        var admin = await env.Account("Admin");
        var nurse = await env.Account("Nurse");
        await db.Users.Where(u => u.Id == owner || u.Id == admin)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.EmailConfirmed, true));
        var parent = new Elderly { FullName = "Test Parent", Address = "Test" };
        parent.Links.Add(new FamilyElderly { UserId = owner, IsPrimary = true });
        parent.Visits.Add(new Visit { NurseId = nurse, RequiresAttention = true, Status = VisitStatus.Completed });
        parent.Visits.Add(new Visit { NurseId = nurse, Status = VisitStatus.Missed });
        parent.Visits.Add(new Visit { NurseId = nurse, Status = VisitStatus.Completed });
        db.ElderlyProfiles.Add(parent);
        await db.SaveChangesAsync();
        var processor = new NotificationProcessor(db, new FailedMail(), TimeProvider.System);
        await processor.QueueAsync(default);
        await processor.QueueAsync(default);
        (await db.Notifications.CountAsync()).ShouldBe(6);
        (await db.Notifications.CountAsync(n => n.UserId == admin && n.EventType == "Flagged")).ShouldBe(0);
        await processor.DeliverNextAsync(default);
        (await db.Notifications.CountAsync(n => n.Attempts == 1 && n.NextAttemptAt != null)).ShouldBe(1);
        env.UserId = owner;
        env.Role = "Family";
        var inbox = env.Services.GetRequiredService<INotificationInbox>();
        (await inbox.CountUnreadAsync(default)).ShouldBe(2);
        var alert = (await inbox.ListAsync(1, 10, default)).Items.First();
        await inbox.MarkReadAsync(alert.Id, default);
        (await inbox.CountUnreadAsync(default)).ShouldBe(1);
        env.UserId = nurse;
        await Should.ThrowAsync<NotFoundException>(() => inbox.MarkReadAsync(alert.Id, default));
        (await db.Visits.CountAsync()).ShouldBe(3);
        db.FamilyElderlyLinks.Remove(parent.Links.Single());
        await db.SaveChangesAsync();
        env.UserId = owner;
        (await inbox.CountUnreadAsync(default)).ShouldBe(0);
        var sender = new FakeMail();
        var delivery = new NotificationProcessor(db, sender, TimeProvider.System);
        foreach (var row in await db.Notifications.Where(n => n.Channel == "Email").ToListAsync())
            row.NextAttemptAt = null;
        await db.SaveChangesAsync();
        while (await delivery.DeliverNextAsync(default)) { }
        sender.Sent.ShouldBe(1);
        (await db.Notifications.CountAsync(n => n.Status == "Suppressed")).ShouldBe(2);
    }

    [IsolatedPostgresFact]
    public async Task UnverifiedFamilyKeepsInboxWithoutEmail()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var owner = await env.Account("Family");
        var nurse = await env.Account("Nurse");
        var parent = new Elderly { FullName = "Test Parent", Address = "Test" };
        parent.Links.Add(new FamilyElderly { UserId = owner, IsPrimary = true });
        parent.Visits.Add(new Visit { NurseId = nurse, RequiresAttention = true, Status = VisitStatus.Completed });
        db.ElderlyProfiles.Add(parent);
        await db.SaveChangesAsync();
        var sender = new FakeMail();
        var processor = new NotificationProcessor(db, sender, TimeProvider.System);
        await processor.QueueAsync(default);
        await processor.DeliverNextAsync(default);
        sender.Sent.ShouldBe(0);
        (await db.Notifications.SingleAsync(n => n.Channel == "Email")).Status.ShouldBe("Suppressed");
        (await db.Notifications.SingleAsync(n => n.Channel == "InApp")).Status.ShouldBe("Delivered");
    }

    private sealed class FakeMail : ElderCare.Application.Interfaces.External.IEmailNotificationService
    {
        public int Sent { get; private set; }
        public Task SendAsync(string recipient, Guid id, CancellationToken ct)
        {
            Sent++;
            return Task.CompletedTask;
        }
    }

    private sealed class FailedMail : ElderCare.Application.Interfaces.External.IEmailNotificationService
    {
        public Task SendAsync(string recipient, Guid id, CancellationToken ct) =>
            throw new InvalidOperationException("Simulated SMTP outage");
    }
}
