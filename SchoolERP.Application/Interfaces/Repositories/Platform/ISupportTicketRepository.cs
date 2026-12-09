using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Help and support requests (the Node app's platform/support.routes.js; EF Core).</summary>
public interface ISupportTicketRepository : IRepository<SupportTicket>
{
    /// <summary>Newest first, at most <paramref name="limit"/>; only one person's when <paramref name="createdBy"/> is given.</summary>
    Task<List<SupportTicket>> ListAsync(int? createdBy, int limit, CancellationToken ct = default);
}
