using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Portal;
using SchoolERP.Application.Modules.Students;

namespace SchoolERP.Application.Registrations;

/// <summary>Families: student logins, parent profiles and the parent/student portal.</summary>
internal static class PortalServiceRegistrations
{
    public static IServiceCollection AddPortalServices(this IServiceCollection services)
    {
        services.AddScoped<IStudentLoginService, StudentLoginService>();
        services.AddScoped<IStudentAccountService, StudentAccountService>();
        services.AddScoped<IParentService, ParentService>();
        services.AddScoped<IPortalService, PortalService>(); // scoped: holds the viewer's children for the request

        return services;
    }
}
