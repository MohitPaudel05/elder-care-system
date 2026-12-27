using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class FamilySharingTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(5, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void MvcValidatesInvitationRelation(int length, bool valid)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        using var provider = services.BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = provider };
        var context = new ActionContext(http, new RouteData(), new ActionDescriptor());
        var request = new InviteFamilyRequest(Guid.NewGuid(), new string('a', length));

        provider.GetRequiredService<IObjectModelValidator>().Validate(context, null, "", request);

        context.ModelState.IsValid.ShouldBe(valid);
    }

    [IsolatedPostgresFact]
    public async Task FamilySharing()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var owner = await env.Account("Family");
        var guest = await env.Account("Family");
        var stranger = await env.Account("Family");
        var parent = new Elderly { FullName = "Test Parent", Address = "Test" };
        parent.Links.Add(new FamilyElderly { UserId = owner, IsPrimary = true });
        db.ElderlyProfiles.Add(parent);
        await db.SaveChangesAsync();
        var access = env.Services.GetRequiredService<IFamilyAccessService>();
        env.Role = "Family";
        env.UserId = owner;
        await access.InviteAsync(parent.Id, new(guest, "Child"), default);
        env.UserId = stranger;
        await Should.ThrowAsync<NotFoundException>(() => access.RespondAsync(parent.Id, true, default));
        env.UserId = guest;
        (await access.InvitationsAsync(default)).Count.ShouldBe(1);
        await access.RespondAsync(parent.Id, true, default);
        await Should.ThrowAsync<NotFoundException>(() => access.RespondAsync(parent.Id, true, default));
        var profiles = env.Services.GetRequiredService<IElderlyService>();
        (await profiles.GetAsync(parent.Id)).FullName.ShouldBe("Test Parent");
        await Should.ThrowAsync<ForbiddenException>(() => profiles.UpdateAsync(parent.Id, new(FullName: "Changed")));
        await Should.ThrowAsync<NotFoundException>(() => access.InviteAsync(parent.Id, new(stranger, "Child"), default));
        env.UserId = owner;
        await access.RevokeAsync(parent.Id, guest, default);
        env.UserId = guest;
        await Should.ThrowAsync<NotFoundException>(() => profiles.GetAsync(parent.Id));
    }
}
