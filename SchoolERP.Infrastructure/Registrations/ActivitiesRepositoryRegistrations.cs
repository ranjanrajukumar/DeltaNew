using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Activities and participants.</summary>
internal static class ActivitiesRepositoryRegistrations
{
    public static IServiceCollection AddActivitiesRepositories(this IServiceCollection services)
    {
        services.AddScoped<IActivityRepository, ActivityRepository>();

        return services;
    }
}
