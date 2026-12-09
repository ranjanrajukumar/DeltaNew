using Microsoft.Extensions.DependencyInjection;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Inventory;
using SchoolERP.Application.Modules.Safety;

namespace SchoolERP.Application.Registrations;

/// <summary>Inventory and safety: store items, stock, purchase orders, assets, staff item requests; clinic, incidents, inspections.</summary>
internal static class InventoryServiceRegistrations
{
    public static IServiceCollection AddInventoryServices(this IServiceCollection services)
    {
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IInventoryRequestService, InventoryRequestService>();
        services.AddScoped<ISafetyService, SafetyService>();

        return services;
    }
}
