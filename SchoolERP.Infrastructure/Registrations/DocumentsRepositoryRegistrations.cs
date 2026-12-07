using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Documents: certificate requests, wording, ID card data.</summary>
internal static class DocumentsRepositoryRegistrations
{
    public static IServiceCollection AddDocumentsRepositories(this IServiceCollection services)
    {
        services.AddScoped<IDocumentRepository, DocumentRepository>();

        return services;
    }
}
