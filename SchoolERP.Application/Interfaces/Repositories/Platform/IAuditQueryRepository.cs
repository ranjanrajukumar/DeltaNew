using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Reading the audit trail (the Node app's platform/audit.routes.js; EF Core).</summary>
public interface IAuditQueryRepository
{
    /// <summary>The distinct areas in the log, A to Z.</summary>
    Task<List<string>> ResourcesAsync(CancellationToken ct = default);

    /// <summary>One page of matching entries, newest first, and how many match in all.</summary>
    Task<(List<AuditLog> Rows, int Total)> PageAsync(AuditFilter filter, int page, int pageSize, CancellationToken ct = default);
}

/// <summary>Audit log filters; null means not filtered. <see cref="To"/> is exclusive; dates are UTC.</summary>
public sealed record AuditFilter(string? Resource, int? UserId, string? Method, DateTime? From, DateTime? To, string? Search);
