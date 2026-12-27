using ElderCare.Application;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Entities;
using ElderCare.Domain.Enums;
using ElderCare.Infrastructure;
using ElderCare.Infrastructure.Identity;
using ElderCare.Infrastructure.Persistence;
using ElderCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Shouldly;

namespace ElderCare.Tests.Integration;

public class VisitSchedulingTests
{
    [Fact]
    public async Task WorkerStartsImmediatelyAndRetriesInFreshScope()
    {
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scopes = 0;
        var services = new ServiceCollection();
        services.AddScoped<IVisitSchedulerService>(_ => new Probe(++scopes, completed));
        await using var provider = services.BuildServiceProvider();
        using var worker = new VisitSchedulingWorker(provider.GetRequiredService<IServiceScopeFactory>(),
            new(true, TimeZoneInfo.Utc, TimeSpan.FromMilliseconds(20), 3), TimeProvider.System,
            NullLogger<VisitSchedulingWorker>.Instance);

        await worker.StartAsync(default);
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(default);
        scopes.ShouldBeGreaterThanOrEqualTo(2);
    }

    private sealed class Probe(int attempt, TaskCompletionSource completed) : IVisitSchedulerService
    {
        public Task<int> GenerateRecurringVisitsAsync(int weeksAhead, CancellationToken ct)
        {
            if (attempt == 1)
                throw new InvalidOperationException("Temporary failure");
            if (weeksAhead == 3)
                completed.TrySetResult();
            return Task.FromResult(0);
        }
    }

    [Fact]
    public void WorkerRegistrationRespectsConfiguration()
    {
        foreach (var enabled in new[] { true, false })
        {
            var services = Services("unused", enabled);
            services.Any(s => s.ServiceType == typeof(IHostedService) &&
                s.ImplementationType == typeof(VisitSchedulingWorker)).ShouldBe(enabled);
        }
    }

    private static ServiceCollection Services(string connection, bool enabled)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connection,
            ["Jwt:Key"] = Guid.NewGuid().ToString("N"),
            ["VisitScheduling:Enabled"] = enabled.ToString()
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(config);
        return services;
    }

    // Opt in only with a disposable, empty PostgreSQL database on loopback.
    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("WECARE_TEST_POSTGRES") == null)
                Skip = "Requires a disposable PostgreSQL database.";
        }
    }

    [PostgresFact]
    public async Task ConcurrentRunsCreateOneSetAndInactiveNurseStopsGeneration()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("WECARE_TEST_POSTGRES"));
        connection.Host.ShouldBe("127.0.0.1");
        connection.Database!.ShouldStartWith("wecare_test_");
        await using var provider = Services(connection.ConnectionString, true).BuildServiceProvider(validateScopes: true);
        await using var setup = provider.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Database.EnsureCreatedAsync()).ShouldBeTrue("Use a fresh empty test database");
        var nurse = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Test Nurse" };
        var parent = new Elderly { FullName = "Test Parent", Address = "Test" };
        db.Users.Add(nurse);
        db.NurseAssignments.Add(new NurseAssignment
        {
            NurseId = nurse.Id, Elderly = parent, StartDate = new(2020, 1, 1),
            RecurringDays = "Monday,Thursday", VisitFrequencyPerWeek = 2
        });
        await db.SaveChangesAsync();

        async Task<int> Generate()
        {
            await using var scope = provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IVisitSchedulerService>().GenerateRecurringVisitsAsync();
        }

        var counts = await Task.WhenAll(Generate(), Generate());
        counts.Order().ShouldBe(new[] { 0, 4 });
        (await db.Visits.Select(v => v.ScheduledDate).Distinct().CountAsync()).ShouldBe(4);
        nurse.IsActive = false;
        await db.SaveChangesAsync();
        (await Generate()).ShouldBe(0);
        (await db.Visits.CountAsync(v => v.Status == VisitStatus.Cancelled)).ShouldBe(4);
    }
}
