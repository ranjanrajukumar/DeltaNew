using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Admissions;

namespace SchoolERP.Application.Registrations;

/// <summary>Admissions: records and pipeline, enquiries, the application form, registration choices. (Record extras are in the core list.)</summary>
internal static class AdmissionsServiceRegistrations
{
    public static IServiceCollection AddAdmissionsServices(this IServiceCollection services)
    {
        services.AddScoped<IAdmissionsService, AdmissionsService>();
        services.AddScoped<IEnquiriesService, EnquiriesService>();
        services.AddScoped<IApplicationFormService, ApplicationFormService>();
        services.AddScoped<IAdmissionChoices, AdmissionChoices>();

        return services;
    }
}
