namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Read-only rows behind the custom reports (Dapper).</summary>
public interface IReportQueryRepository
{
    /// <summary>
    /// Every row of a report dataset (settings/data.service.js EXPORTS[key].rows), keyed by the dataset's camelCase column names.
    /// Values are strings (dates as yyyy-MM-dd), doubles, or null. An unknown key gives no rows.
    /// </summary>
    Task<List<Dictionary<string, object?>>> DatasetRowsAsync(string dataset, CancellationToken ct = default);
}
