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

public class AccountApiTests
{
    private const string Auth = "/api/v1/auth/";
    private const string Email = "family@example.invalid";
    private static string Password() => Guid.NewGuid().ToString("N") + "Aa1!";

    private sealed class Inbox : IPasswordResetEmail, IVerificationEmail
    {
        public TaskCompletionSource<(string Recipient, string Token)> Verification { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SendVerificationAsync(string recipient, string token, CancellationToken ct)
        {
            Verification.TrySetResult((recipient, token));
            return Task.CompletedTask;
        }

        public TaskCompletionSource<(string Recipient, string Token)> Mail { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SendResetAsync(string recipient, string token, CancellationToken ct)
        {
            Mail.TrySetResult((recipient, token));
            return Task.CompletedTask;
        }
    }

    private static WebApplicationFactory<Program> CreateApi(FeatureDatabase env, Inbox inbox, bool enabled = true)
    {
        var connection = env.Db.Database.GetConnectionString();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", connection);
            builder.UseSetting("Jwt:Key", Password());
            builder.UseSetting("Smtp:Enabled", enabled.ToString());
            builder.UseSetting("SeedAdmin:Email", "");
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IPasswordResetEmail>(inbox);
                services.AddSingleton<IVerificationEmail>(inbox);
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection));
            });
        });
    }

    private static async Task SignUp(HttpClient client, string email, string? password = null)
    {
        var response = await client.PostAsJsonAsync(Auth + "register",
            new { fullName = "Test Family", email, password = password ?? Password() });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var session = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
    }

    [IsolatedPostgresFact]
    public async Task ProfileUpdatesOnlyTheCallerAndPreservesOmittedFields()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        await using var api = CreateApi(env, new Inbox(), enabled: false);
        using var client = api.CreateClient();
        using var other = api.CreateClient();
        Task<HttpResponseMessage> Patch(object body) => client.PatchAsJsonAsync(Auth + "me", body);
        (await Patch(new { fullName = "Test" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await SignUp(client, Email);
        await SignUp(other, "other@example.invalid");
        var second = await other.GetFromJsonAsync<CurrentUserResponse>(Auth + "me");
        foreach (var body in new object[]
        {
            new { }, new { fullName = " " }, new { fullName = new string('x', 101) },
            new { phoneNumber = "bad" }, new { phoneNumber = "" },
            new { fullName = "Test", userId = second!.Id }, new { fullName = "Test", role = "Admin" },
            new { fullName = "Test", emailConfirmed = true }, new { fullName = "Test", email = second.Email }
        })
            (await Patch(body)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var phone = new { phoneNumber = "+9779800000001" };
        (await Patch(phone)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var update = await Patch(new { fullName = "  Updated Family  " });
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profile = await update.Content.ReadFromJsonAsync<CurrentUserResponse>();
        profile!.FullName.ShouldBe("Updated Family");
        profile.PhoneNumber.ShouldBe(phone.phoneNumber);
        profile.Email.ShouldBe(Email);
        profile.Role.ShouldBe("Family");
        profile.EmailConfirmed.ShouldBeFalse();
        (await client.GetFromJsonAsync<CurrentUserResponse>(Auth + "me")).ShouldBe(profile);
        (await other.PatchAsJsonAsync(Auth + "me", phone)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await other.GetFromJsonAsync<CurrentUserResponse>(Auth + "me")).ShouldBe(second);
        (await Patch(new { phoneNumber = (string?)null })).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetFromJsonAsync<CurrentUserResponse>(Auth + "me"))!.PhoneNumber.ShouldBeNull();
    }

    [IsolatedPostgresFact]
    public async Task PasswordChangeRequiresCurrentPasswordAndRevokesAllSessions()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        await using var api = CreateApi(env, new Inbox(), enabled: false);
        using var client = api.CreateClient();
        using var otherSession = api.CreateClient();
        var original = Password();
        var replacement = Password();
        Task<HttpResponseMessage> Change(string currentPassword, string newPassword) =>
            client.PostAsJsonAsync(Auth + "change-password", new { currentPassword, newPassword });
        Task<HttpResponseMessage> Login(string password) =>
            otherSession.PostAsJsonAsync(Auth + "login", new { email = Email, password });

        (await Change(original, replacement)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await SignUp(client, Email, original);
        var login = await Login(original);
        var session = await login.Content.ReadFromJsonAsync<AuthResponse>();
        otherSession.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
        (await Change(Password(), replacement)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Change(original, original)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Change(original, "weakpassword")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await otherSession.GetAsync(Auth + "me")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await Change(original, replacement)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync(Auth + "me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await otherSession.GetAsync(Auth + "me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        otherSession.DefaultRequestHeaders.Authorization = null;
        (await Login(original)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Login(replacement)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [IsolatedPostgresFact]
    public async Task VerificationRequiresSignedInOwnerAndRejectsReplay()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var inbox = new Inbox();
        await using var api = CreateApi(env, inbox);
        using var client = api.CreateClient();
        using var other = api.CreateClient();
        await SignUp(client, Email);
        var mail = await inbox.Verification.Task.WaitAsync(TimeSpan.FromSeconds(10));
        mail.Recipient.ShouldBe(Email);
        Task<HttpResponseMessage> Verify(HttpClient caller, string token) =>
            caller.PostAsJsonAsync(Auth + "verify-email", new { token });
        (await Verify(other, mail.Token)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await other.PostAsync(Auth + "resend-verification-email", null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await SignUp(other, "other@example.invalid");
        (await Verify(other, mail.Token)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Verify(client, " ")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await client.GetFromJsonAsync<CurrentUserResponse>(Auth + "me"))!.EmailConfirmed.ShouldBeFalse();
        (await Verify(client, mail.Token)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<CurrentUserResponse>(Auth + "me"))!.EmailConfirmed.ShouldBeTrue();
        (await Verify(client, mail.Token)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await other.GetFromJsonAsync<CurrentUserResponse>(Auth + "me"))!.EmailConfirmed.ShouldBeFalse();
    }

    [IsolatedPostgresFact]
    public async Task ResendWorksForExistingAccountAfterDisabledSmtpRegistration()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var inbox = new Inbox();
        var password = Password();
        await using (var disabled = CreateApi(env, inbox, enabled: false))
        {
            using var first = disabled.CreateClient();
            var response = await first.PostAsJsonAsync(Auth + "register",
                new { fullName = "Test Family", email = Email, password });
            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var session = await response.Content.ReadFromJsonAsync<AuthResponse>();
            first.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
            (await first.PostAsync(Auth + "resend-verification-email", null))
                .StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        }
        inbox.Verification.Task.IsCompleted.ShouldBeFalse();
        await using var api = CreateApi(env, inbox);
        using var client = api.CreateClient();
        var login = await client.PostAsJsonAsync(Auth + "login", new { email = Email, password });
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth!.AccessToken);
        (await client.PostAsync(Auth + "resend-verification-email", null)).StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var mail = await inbox.Verification.Task.WaitAsync(TimeSpan.FromSeconds(10));
        mail.Recipient.ShouldBe(Email);
        (await client.PostAsJsonAsync(Auth + "verify-email", new { mail.Token }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [IsolatedPostgresFact]
    public async Task VerificationRejectsResetTokensInactiveAccountsAndExpiredTokens()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var users = env.Services.GetRequiredService<UserManager<ApplicationUser>>();
        var verification = env.Services.GetRequiredService<IEmailVerificationService>();
        var user = new ApplicationUser { FullName = "Family", Email = Email, UserName = Email };
        (await users.CreateAsync(user, Password())).Succeeded.ShouldBeTrue();
        Task Invalid(string token) => Should.ThrowAsync<FluentValidation.ValidationException>(
            () => verification.VerifyAsync(user.Id, new(token)));
        await Invalid(await users.GeneratePasswordResetTokenAsync(user));
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        user.IsActive = false;
        await Invalid(token);
        user.IsActive = true;
        env.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value.TokenLifespan =
            TimeSpan.FromMinutes(-1);
        await Invalid(token);
        user.EmailConfirmed.ShouldBeFalse();
    }

    [IsolatedPostgresFact]
    public async Task ResetRevokesJwtAndRejectsReplay()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var inbox = new Inbox();
        await using var api = CreateApi(env, inbox);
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
