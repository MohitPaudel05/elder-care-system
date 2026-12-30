using ElderCare.Application.Features.Auth;
using ElderCare.Application.Features.Users;
using ElderCare.Application.Interfaces.External;
using ElderCare.Application.Interfaces.Repositories;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Infrastructure.Services;
using ElderCare.Infrastructure.Identity;
using ElderCare.Infrastructure.Persistence;
using ElderCare.Infrastructure.Persistence.Seed;
using ElderCare.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ElderCare.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        var scheduling = VisitSchedulingOptions.Load(configuration);
        services.AddSingleton(scheduling);
        var missed = MissedVisitOptions.Load(configuration);
        services.AddSingleton(missed);
        services.AddScoped<MissedVisitDetector>();
        if (missed.Enabled)
            services.AddHostedService<MissedVisitWorker>();
        services.AddSingleton<TimeProvider>(new CareTimeProvider(scheduling.TimeZone));
        services.AddScoped<IVisitSchedulerService, PostgresVisitScheduler>();
        if (scheduling.Enabled)
            services.AddHostedService<VisitSchedulingWorker>();
        services.AddSingleton(JwtSettings.FromConfiguration(configuration));

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

        services.AddDataProtection();
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = TimeSpan.FromMinutes(AccountEmailQueue.LifetimeMinutes));
        services.AddSingleton<AccountEmailQueue>();
        services.AddScoped<IEmailVerificationService, EmailVerificationService>();
        services.AddScoped<IVerificationEmail, Services.EmailNotificationService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IPasswordResetEmail, Services.EmailNotificationService>();
        services.AddHostedService<AccountEmailWorker>();

        services.AddScoped<JwtTokenService>();
        services.AddScoped<ITokenService>(sp => sp.GetRequiredService<JwtTokenService>());
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IdentitySeeder>();

        services.AddScoped<ElderCare.Application.Interfaces.Services.IFamilyAccessService, Services.FamilyAccessService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IElderlyRepository, ElderlyRepository>();
        services.AddScoped<IEmergencyContactRepository, EmergencyContactRepository>();
        services.AddScoped<INurseProfileRepository, NurseProfileRepository>();
        services.AddScoped<INurseAssignmentRepository, NurseAssignmentRepository>();
        services.AddScoped<IVisitRepository, VisitRepository>();
        services.AddScoped<IAdminReports, AdminReports>();
        services.AddScoped<INotificationInbox, NotificationInbox>();
        services.AddScoped<NotificationProcessor>();
        services.AddHostedService<NotificationWorker>();
        services.AddScoped<IEmailNotificationService, ElderCare.Infrastructure.Services.EmailNotificationService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
