using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Transport: vehicles, routes, stops, riders, boarding attendance, maintenance, GPS tracking.</summary>
internal static class TransportRepositoryRegistrations
{
    public static IServiceCollection AddTransportRepositories(this IServiceCollection services)
    {
        services.AddScoped<ITransportRepository, TransportRepository>();

        return services;
    }
}
