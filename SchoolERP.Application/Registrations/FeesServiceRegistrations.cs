using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Fees;

namespace SchoolERP.Application.Registrations;

/// <summary>Fees, payments, refunds, adjustments, fee structures and groups, bookkeeping. (IFeeBilling is in the core list.)</summary>
internal static class FeesServiceRegistrations
{
    public static IServiceCollection AddFeesServices(this IServiceCollection services)
    {
        services.AddScoped<IFeesService, FeesService>();
        services.AddScoped<IFeeGroupsService, FeeGroupsService>();

        return services;
    }
}
