using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Families: student logins, parent profiles and the portal's reads.</summary>
internal static class PortalRepositoryRegistrations
{
    public static IServiceCollection AddPortalRepositories(this IServiceCollection services)
    {
        services.AddScoped<IStudentAccountRepository, StudentAccountRepository>();
        services.AddScoped<IParentRepository, ParentRepository>();
        services.AddScoped<IPortalRepository, PortalRepository>();

        return services;
    }
}
