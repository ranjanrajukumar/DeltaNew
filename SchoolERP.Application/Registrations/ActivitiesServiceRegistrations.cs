using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Activities;

namespace SchoolERP.Application.Registrations;

/// <summary>Activities: events, trips, clubs, participants, consent, billing.</summary>
internal static class ActivitiesServiceRegistrations
{
    public static IServiceCollection AddActivitiesServices(this IServiceCollection services)
    {
        services.AddScoped<IActivityService, ActivityService>();

        return services;
    }
}
