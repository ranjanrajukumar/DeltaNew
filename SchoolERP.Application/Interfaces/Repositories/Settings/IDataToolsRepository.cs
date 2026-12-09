namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>
/// The lookups and inserts of the spreadsheet importers (settings/importers.js). The export and report rows come from
/// <see cref="IReportQueryRepository"/>.
/// </summary>
public interface IDataToolsRepository
{
    /// <summary>Every row of a table (deleted rows left out), read-only.</summary>
    Task<List<T>> AllAsync<T>(CancellationToken ct = default) where T : class;

    /// <summary>How many rows of a table there are (deleted rows not counted).</summary>
    Task<int> CountAsync<T>(CancellationToken ct = default) where T : class;

    Task<List<string>> StudentAdmissionNosAsync(CancellationToken ct = default);

    /// <summary>The highest staff id (deleted rows not counted); 0 when there is no staff.</summary>
    Task<int> MaxStaffIdAsync(CancellationToken ct = default);

    /// <summary>Every staff number, deleted rows included (the column is unique).</summary>
    Task<List<string>> AllStaffNosAsync(CancellationToken ct = default);

    void Add<T>(T entity) where T : class;

    void AddRange<T>(IEnumerable<T> entities) where T : class;
}
