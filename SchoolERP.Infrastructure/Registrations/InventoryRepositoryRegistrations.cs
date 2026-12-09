using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Repositories;

namespace SchoolERP.Infrastructure.Registrations;

/// <summary>Inventory and safety: items, stock movements, purchase orders, assets, item requests; clinic visits, incidents, inspections.</summary>
internal static class InventoryRepositoryRegistrations
{
    public static IServiceCollection AddInventoryRepositories(this IServiceCollection services)
    {
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<ISafetyRepository, SafetyRepository>();

        return services;
    }
}
