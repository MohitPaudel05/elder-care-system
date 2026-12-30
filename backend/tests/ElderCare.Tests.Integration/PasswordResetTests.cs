using System.Net;
using System.Net.Http.Json;
using ElderCare.Application.Features.Auth;
using ElderCare.Infrastructure.Identity;
using ElderCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class PasswordResetTests
{
    private const string Auth = "/api/v1/auth/";
    private const string Email = "family@example.invalid";
    private static string Password() => Guid.NewGuid().ToString("N") + "Aa1!";

    private sealed class Inbox : IPasswordResetEmail
    {
        public TaskCompletionSource<(string Recipient, string Token)> Mail { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SendResetAsync(string recipient, string token, CancellationToken ct)
        {
            Mail.TrySetResult((recipient, token));
            return Task.CompletedTask;
        }
    }

    [IsolatedPostgresFact]
    public async Task ResetRevokesJwtAndRejectsReplay()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var connection = env.Db.Database.GetConnectionString();
        var inbox = new Inbox();
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", connection);
            builder.UseSetting("Jwt:Key", Password());
            builder.UseSetting("Smtp:Enabled", "true");
            builder.UseSetting("SeedAdmin:Email", "");
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IPasswordResetEmail>(inbox);
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection));
            });
        });
        using var client = api.CreateClient();
        var original = Password();
        var registration = await client.PostAsJsonAsync(Auth + "register",
            new { fullName = "Test Family", email = Email, password = original });
        registration.StatusCode.ShouldBe(HttpStatusCode.Created);
        var session = await registration.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
        (await client.GetAsync(Auth + "me")).StatusCode.ShouldBe(HttpStatusCode.OK);
        client.DefaultRequestHeaders.Authorization = null;

        var unknown = await client.PostAsJsonAsync(Auth + "forgot-password", new { email = "unknown@example.invalid" });
        var known = await client.PostAsJsonAsync(Auth + "forgot-password", new { email = Email });
        known.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        unknown.StatusCode.ShouldBe(known.StatusCode);
        (await unknown.Content.ReadAsStringAsync()).ShouldBe(await known.Content.ReadAsStringAsync());
        var mail = await inbox.Mail.Task.WaitAsync(TimeSpan.FromSeconds(10));
        mail.Recipient.ShouldBe(Email);
        var replacement = Password();
        Task<HttpResponseMessage> Reset(string token, string newPassword) =>
            client.PostAsJsonAsync(Auth + "reset-password", new { email = Email, token, newPassword });

        (await Reset("invalid", replacement)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Reset(mail.Token, "weakpassword")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Reset(mail.Token, replacement)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await Reset(mail.Token, Password())).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        (await client.GetAsync(Auth + "me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        client.DefaultRequestHeaders.Authorization = null;
        Task<HttpResponseMessage> Login(string password) =>
            client.PostAsJsonAsync(Auth + "login", new { email = Email, password });
        (await Login(original)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Login(replacement)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.PostAsJsonAsync(Auth + "forgot-password", new { email = "invalid" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync(Auth + "forgot-password", new { email = Email }))
            .StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [IsolatedPostgresFact]
    public async Task RejectsExpiredCrossAccountAndInactiveResets()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var users = env.Services.GetRequiredService<UserManager<ApplicationUser>>();
        var reset = env.Services.GetRequiredService<IPasswordResetService>();
        reset.TryRequest(Email).ShouldBeFalse();
        var user = new ApplicationUser { FullName = "Test", Email = Email, UserName = Email };
        (await users.CreateAsync(user, Password())).Succeeded.ShouldBeTrue();
        var other = new ApplicationUser { FullName = "Other", Email = "other@example.invalid", UserName = "other" };
        (await users.CreateAsync(other, Password())).Succeeded.ShouldBeTrue();
        var token = await users.GeneratePasswordResetTokenAsync(user);
        Task Invalid(string email) => Should.ThrowAsync<FluentValidation.ValidationException>(
            () => reset.ResetAsync(new(email, token, Password())));
        await Invalid(other.Email);
        user.IsActive = false;
        await Invalid(Email);
        user.IsActive = true;
        var options = env.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;
        options.TokenLifespan.ShouldBe(TimeSpan.FromMinutes(30));
        options.TokenLifespan = TimeSpan.FromMinutes(-1);
        await Invalid(Email);
    }
}
