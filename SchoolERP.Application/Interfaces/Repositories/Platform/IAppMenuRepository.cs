using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>The app and website menus (the Node app's appmenu/appmenu.service.js; EF Core).</summary>
public interface IAppMenuRepository : IRepository<AppMenuItem>
{
    /// <summary>One audience's items by position then id (only active ones when <paramref name="activeOnly"/>), read-only.</summary>
    Task<List<AppMenuItem>> ListAsync(string audience, bool activeOnly, CancellationToken ct = default);

    /// <summary>One audience's items, tracked.</summary>
    Task<List<AppMenuItem>> ListTrackedAsync(string audience, CancellationToken ct = default);

    /// <summary>The item with this key, tracked; null when none.</summary>
    Task<AppMenuItem?> FindByKeyAsync(string audience, string key, CancellationToken ct = default);
}
