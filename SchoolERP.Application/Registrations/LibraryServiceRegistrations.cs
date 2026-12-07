using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Library;

namespace SchoolERP.Application.Registrations;

/// <summary>Library: books, loans and fines, reservations, categories, cards.</summary>
internal static class LibraryServiceRegistrations
{
    public static IServiceCollection AddLibraryServices(this IServiceCollection services)
    {
        services.AddScoped<ILibraryService, LibraryService>();

        return services;
    }
}
