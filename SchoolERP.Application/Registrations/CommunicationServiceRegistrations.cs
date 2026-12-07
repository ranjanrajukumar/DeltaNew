using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Communication;

namespace SchoolERP.Application.Registrations;

/// <summary>Communication: feedback and grievances.</summary>
internal static class CommunicationServiceRegistrations
{
    public static IServiceCollection AddCommunicationServices(this IServiceCollection services)
    {
        services.AddScoped<IFeedbackService, FeedbackService>();

        return services;
    }
}
