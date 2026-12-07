using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Library: books, loans, reservations, categories, cards.</summary>
internal static class LibraryRepositoryRegistrations
{
    public static IServiceCollection AddLibraryRepositories(this IServiceCollection services)
    {
        services.AddScoped<ILibraryRepository, LibraryRepository>();

        return services;
    }
}
