using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Fees, payments, refunds, fee groups, bookkeeping. (IFeeRepository itself is in the core list: students bill fees too.)</summary>
internal static class FeesRepositoryRegistrations
{
    public static IServiceCollection AddFeesRepositories(this IServiceCollection services)
    {
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IFeeGroupRepository, FeeGroupRepository>();
        services.AddScoped<IBookkeepingRepository, BookkeepingRepository>();

        return services;
    }
}
