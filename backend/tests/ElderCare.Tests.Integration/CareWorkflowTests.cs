using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ElderCare.Application.Features.Auth;
using ElderCare.Application.Features.Visits;
using ElderCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class CareWorkflowTests
{
    private const string Root = "/api/v1/";
    private static string Password() => Guid.NewGuid().ToString("N") + "Aa1!";

    private static async Task<Guid> Create(HttpClient caller, string route, object data)
    {
        var response = await caller.PostAsJsonAsync(Root + route, data);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task Authenticate(HttpClient client, string email, string password, bool register = false)
    {
        var result = await client.PostAsJsonAsync(Root + "auth/" + (register ? "register" : "login"),
            new { fullName = "Test Family", email, password });
        result.EnsureSuccessStatusCode();
        var auth = await result.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth!.AccessToken);
    }

    [IsolatedPostgresFact]
    public async Task FamilyAdminAndNurseCompleteAHomeVisitWithoutLeakingRecords()
    {
        await using var env = new FeatureDatabase();
        await env.Db.Database.MigrateAsync();
        var connection = env.Db.Database.GetConnectionString();
        var adminPassword = Password();
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", connection);
            builder.UseSetting("Jwt:Key", Password());
            builder.UseSetting("SeedAdmin:Email", "admin@example.invalid");
            builder.UseSetting("SeedAdmin:Password", adminPassword);
            builder.UseSetting("Smtp:Enabled", "false");
            builder.UseSetting("MissedVisits:Enabled", "false");
            builder.UseSetting("VisitScheduling:Enabled", "false");
            builder.ConfigureServices(s => s.AddDbContext<AppDbContext>(o => o.UseNpgsql(connection)));
        });
        using var admin = api.CreateClient();
        using var family = api.CreateClient();
        using var stranger = api.CreateClient();
        using var nurse = api.CreateClient();
        await Authenticate(admin, "admin@example.invalid", adminPassword);
        await Authenticate(family, "family@example.invalid", Password(), true);
        await Authenticate(stranger, "other@example.invalid", Password(), true);
        var password = Password();
        var nurseId = await Create(admin, "admin/users", new
            { fullName = "Test Nurse", email = "nurse@example.invalid", password, role = "Nurse" });
        await Authenticate(nurse, "nurse@example.invalid", password);
        var profile = Root + $"nurses/{nurseId}";
        (await admin.PostAsJsonAsync(profile + "/profile", new
        {
            licenseNumber = "TEST1234", qualification = "Nursing", yearsOfExperience = 5,
            specialization = "Care", serviceArea = "Test", bio = "Private"
        })).EnsureSuccessStatusCode();
        var publicView = await stranger.GetFromJsonAsync<JsonElement>(profile);
        foreach (var field in new[] { "email", "phoneNumber", "licenseNumber", "bio" })
            publicView.TryGetProperty(field, out _).ShouldBeFalse();

        var id = await Create(family, "elderly", new { fullName = "Test Parent", dateOfBirth = "1950-01-01",
            gender = "Male", address = "Fictional Street", relation = "Father" });
        var parent = $"elderly/{id}";
        (await stranger.GetAsync(Root + parent)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await Create(family, parent + "/emergency-contacts", new
            { name = "Test Contact", phoneNumber = "+9779800000001", relationship = "Son", priority = 1 });
        var clock = api.Services.GetRequiredService<TimeProvider>();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var assignment = await Create(admin, "admin/nurse-assignments", new
        {
            nurseId, elderlyId = id, startDate = today, visitFrequencyPerWeek = 2,
            recurringDays = new[] { today.DayOfWeek.ToString(), today.AddDays(1).DayOfWeek.ToString() }
        });
        var home = Root + $"nurse/parents/{id}";
        (await family.GetAsync(home)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var details = await nurse.GetFromJsonAsync<JsonElement>(home);
        details.GetProperty("address").GetString().ShouldBe("Fictional Street");
        details.GetProperty("emergencyContacts").GetArrayLength().ShouldBe(1);

        (await admin.PostAsync(Root + "admin/visits/generate-recurring", null)).EnsureSuccessStatusCode();
        var visits = await nurse.GetFromJsonAsync<List<VisitResponse>>(Root + "nurse/visits");
        var current = visits!.Single(v => v.ScheduledDate == today);
        var future = visits!.Single(v => v.ScheduledDate == today.AddDays(1));
        var complete = Root + $"visits/{current.Id}/complete";
        (await nurse.PostAsJsonAsync(complete, new { })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await nurse.PostAsJsonAsync(Root + $"visits/{future.Id}/complete", new { observations = "Test" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var assessment = new { observations = "Test", requiresAttention = true, attentionDetails = "Follow up",
            vitals = new { heartRate = 72 } };
        (await family.PostAsJsonAsync(complete, assessment)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await nurse.PostAsJsonAsync(complete, assessment)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await nurse.PostAsJsonAsync(complete, assessment)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await Create(nurse, "visits/adhoc", new { elderlyId = id, visitedAt = clock.GetUtcNow(), observations = "Notes only" });
        var latest = Root + parent + "/vitals/latest";
        (await family.GetFromJsonAsync<VitalsHistoryPointResponse>(latest))!.HeartRate.ShouldBe(72);
        (await stranger.GetAsync(latest)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await family.GetFromJsonAsync<List<VisitResponse>>(Root + parent + "/visits?pageSize=1&page=2"))!
            .Count.ShouldBe(1);
        (await admin.PostAsync(Root + $"admin/nurse-assignments/{assignment}/end", null))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await nurse.GetAsync(home)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await nurse.GetAsync(latest)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
