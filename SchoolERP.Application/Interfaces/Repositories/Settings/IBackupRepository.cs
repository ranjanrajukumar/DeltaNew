using System.Text.Json.Nodes;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>
/// Whole-database backup and restore with raw SQL (the Node app's data.service.js): every table of the data model, by its
/// own (snake_case) table and column names.
/// </summary>
public interface IBackupRepository
{
    /// <summary>The name of every table of the data model, sorted.</summary>
    IReadOnlyList<string> Tables();

    /// <summary>How many rows each table holds (all rows, deleted ones included: they are data too).</summary>
    Task<Dictionary<string, long>> CountRowsAsync(CancellationToken ct = default);

    /// <summary>
    /// Every row of a table as plain JSON values. Dates are written as the database holds them (UTC): a date column as
    /// YYYY-MM-DD, a date-time as YYYY-MM-DD HH:MM:SS; binary data as base64.
    /// </summary>
    Task<List<JsonObject>> ReadTableAsync(string table, CancellationToken ct = default);

    /// <summary>The column names of a table in the live schema.</summary>
    Task<HashSet<string>> ColumnsAsync(string table, CancellationToken ct = default);

    /// <summary>
    /// Deletes every row of every table and inserts the given rows, in one transaction with the foreign-key checks off while it
    /// runs: if anything fails the database is left as it was. Returns how many rows were inserted.
    /// </summary>
    Task<int> ReplaceAllAsync(IReadOnlyDictionary<string, List<JsonObject>> tables, CancellationToken ct = default);
}
