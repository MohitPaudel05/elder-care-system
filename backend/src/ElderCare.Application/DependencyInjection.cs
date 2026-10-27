using ElderCare.Application.Features.Auth;

using FluentValidation;

using Microsoft.Extensions.DependencyInjection;

namespace ElderCare.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
        return services;
    }
}