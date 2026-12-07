using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Hostel;

namespace SchoolERP.Application.Registrations;

/// <summary>Hostel: hostels, rooms, allocation, fees, roll call, mess menu, visitors.</summary>
internal static class HostelServiceRegistrations
{
    public static IServiceCollection AddHostelServices(this IServiceCollection services)
    {
        services.AddScoped<IHostelService, HostelService>();

        return services;
    }
}
