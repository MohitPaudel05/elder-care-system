using ElderCare.Application.Common.Exceptions;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class AccountRevocationTests
{
    [IsolatedPostgresFact]
    public async Task AccountRevocation()
    {
        await using var env = new FeatureDatabase();
        var db = env.Db;
        await db.Database.MigrateAsync();
        var id = await env.Account("Family");
        var auth = env.Services.GetRequiredService<ElderCare.Application.Features.Auth.IAuthService>();
        var users = env.Services.GetRequiredService<ElderCare.Application.Features.Users.IUserManagementService>();
        async Task<string> Version() => ElderCare.Infrastructure.Identity.JwtTokenService.SessionVersion(
            (await db.Users.SingleAsync(u => u.Id == id)).SecurityStamp!);
        var initial = await Version();
        (await auth.IsSessionValidAsync(id, "Family", initial)).ShouldBeTrue();
        (await auth.IsSessionValidAsync(id, "Admin", initial)).ShouldBeFalse();
        await auth.LogoutAsync(id);
        (await auth.IsSessionValidAsync(id, "Family", initial)).ShouldBeFalse();
        var second = await Version();
        env.UserId = await env.Account("Admin");
        await users.SetActiveAsync(id, false);
        (await auth.IsSessionValidAsync(id, "Family", second)).ShouldBeFalse();
        await users.SetActiveAsync(id, true);
        (await auth.IsSessionValidAsync(id, "Family", second)).ShouldBeFalse();
        (await auth.IsSessionValidAsync(id, "Family", await Version())).ShouldBeTrue();
    }
}
