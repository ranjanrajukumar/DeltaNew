namespace SchoolERP.Application.Interfaces;

/// <summary>
/// The save and transaction boundary services use. All repositories of a request share one unit of work, so saving through
/// it (or through any repository) saves every pending change.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Runs <paramref name="work"/> in one transaction (joins the current one if a transaction is already open).</summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default);

    /// <summary>
    /// Forgets every change not yet saved (new rows are dropped, edited rows get their loaded values back), so a step that
    /// failed halfway does not leave changes behind for the next save.
    /// </summary>
    void DiscardChanges();

    /// <summary>
    /// Stops tracking every loaded row (call after saving). Needed before deleting a row whose children were loaded tracked:
    /// EF refuses to remove a parent while it tracks required children, and the soft-delete rules cascade to them anyway.
    /// </summary>
    void ClearTracking();
}
