using ElderCare.Application.Features.Auth;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ElderCare.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

        services.AddScoped<IRegistrationService, RegistrationService>();

        services.AddScoped<IElderlyService, ElderlyService>();
        services.AddScoped<IEmergencyContactService, EmergencyContactService>();
        services.AddScoped<INurseProfileService, NurseProfileService>();
        services.AddScoped<INurseAssignmentService, NurseAssignmentService>();
        services.AddScoped<IVisitService, VisitService>();
        services.AddScoped<IVisitSchedulerService, VisitSchedulerService>();

        return services;
    }
}