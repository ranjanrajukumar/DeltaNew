using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Documents;

namespace SchoolERP.Application.Registrations;

/// <summary>Documents: certificate requests, certificate wording, ID cards and their design.</summary>
internal static class DocumentsServiceRegistrations
{
    public static IServiceCollection AddDocumentsServices(this IServiceCollection services)
    {
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IDocumentTemplateService, DocumentTemplateService>();
        services.AddScoped<IIdCardDesignService, IdCardDesignService>();

        return services;
    }
}
