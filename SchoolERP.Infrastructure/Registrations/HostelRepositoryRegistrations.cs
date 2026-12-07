using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Hostel: hostels, rooms, allocations, roll call, mess menu, visitors.</summary>
internal static class HostelRepositoryRegistrations
{
    public static IServiceCollection AddHostelRepositories(this IServiceCollection services)
    {
        services.AddScoped<IHostelRepository, HostelRepository>();

        return services;
    }
}
