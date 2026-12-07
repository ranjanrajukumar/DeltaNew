using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Transport;

namespace SchoolERP.Application.Registrations;

/// <summary>Transport: fleet, routes, riders, fees, boarding attendance, GPS tracking.</summary>
internal static class TransportServiceRegistrations
{
    public static IServiceCollection AddTransportServices(this IServiceCollection services)
    {
        services.AddScoped<ITransportService, TransportService>();

        return services;
    }
}
