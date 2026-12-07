using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Communication: feedback and grievances.</summary>
internal static class CommunicationRepositoryRegistrations
{
    public static IServiceCollection AddCommunicationRepositories(this IServiceCollection services)
    {
        services.AddScoped<IFeedbackRepository, FeedbackRepository>();

        return services;
    }
}
