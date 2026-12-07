using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Admissions: enquiries, applications, documents, and what enrolment touches. (Record extras are in the core list.)</summary>
internal static class AdmissionsRepositoryRegistrations
{
    public static IServiceCollection AddAdmissionsRepositories(this IServiceCollection services)
    {
        services.AddScoped<IAdmissionRepository, AdmissionRepository>();
        services.AddScoped<IEnrolmentRepository, EnrolmentRepository>();

        return services;
    }
}
