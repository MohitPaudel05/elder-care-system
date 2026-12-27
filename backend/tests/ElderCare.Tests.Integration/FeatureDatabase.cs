using ElderCare.Application;
using ElderCare.Application.Common.Abstractions;
using ElderCare.Infrastructure;
using ElderCare.Infrastructure.Identity;
using ElderCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace ElderCare.Tests.Integration;

internal sealed class IsolatedPostgresFactAttribute : FactAttribute
{
    public IsolatedPostgresFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("WECARE_FEATURE_TEST_POSTGRES") == null)
            Skip = "Requires a disposable local PostgreSQL instance.";
    }
}

internal sealed class FeatureDatabase : IAsyncDisposable, ICurrentUser
{
    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;
    public IServiceProvider Services => _scope.ServiceProvider;
    public AppDbContext Db => Services.GetRequiredService<AppDbContext>();
    public Guid? UserId { get; set; }
    public bool IsAuthenticated => UserId.HasValue;
    public string? Role { get; set; }

    public FeatureDatabase()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("WECARE_FEATURE_TEST_POSTGRES"));
        connection.Host.ShouldBe("127.0.0.1");
        connection.Database!.ShouldStartWith("wecare_test_");
        connection.Database = "wecare_test_" + Guid.NewGuid().ToString("N");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connection.ConnectionString,
            ["Jwt:Key"] = Guid.NewGuid().ToString("N")
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<ICurrentUser>(this);
        services.AddApplication();
        services.AddInfrastructure(config);
        _provider = services.BuildServiceProvider(validateScopes: true);
        _scope = _provider.CreateAsyncScope();
    }

    public async Task<Guid> Account(string role)
    {
        var id = Guid.NewGuid();
        var group = await Db.Roles.SingleOrDefaultAsync(r => r.Name == role);
        if (group == null)
        {
            group = new ApplicationRole(role) { Id = Guid.NewGuid(), NormalizedName = role.ToUpperInvariant() };
            Db.Roles.Add(group);
        }
        Db.Users.Add(new ApplicationUser { Id = id, FullName = "Test", UserName = $"{id}@example.com", Email = $"{id}@example.com", SecurityStamp = Guid.NewGuid().ToString() });
        Db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = group.Id });
        await Db.SaveChangesAsync();
        return id;
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }
}
