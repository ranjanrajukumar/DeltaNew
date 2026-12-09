using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

/// <summary>
/// Whole-database backup and restore on SQL Server. The tables are those of the EF Core model (the migrations history is left
/// alone). Restore turns every table's constraints off (NOCHECK) while it deletes and bulk-inserts, inside one transaction.
/// </summary>
public sealed class BackupRepository(ApplicationDbContext db) : IBackupRepository
{
    private sealed record ColumnInfo(string Name, string Type, bool Writable);

    private IReadOnlyList<string>? _tables;

    private static string Quote(string name) => $"[{name.Replace("]", "]]")}]";

    public IReadOnlyList<string> Tables() => _tables ??= db.Model.GetEntityTypes()
        .Where(e => e.GetViewName() is null)
        .Select(e => e.GetTableName())
        .OfType<string>()
        .Distinct()
        .OrderBy(t => t, StringComparer.Ordinal)
        .ToList();

    private async Task<SqlConnection> OpenAsync(CancellationToken ct)
    {
        var connection = (SqlConnection)db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open) await db.Database.OpenConnectionAsync(ct);
        return connection;
    }

    public async Task<Dictionary<string, long>> CountRowsAsync(CancellationToken ct = default)
    {
        var connection = await OpenAsync(ct);
        var counts = new Dictionary<string, long>();
        foreach (var table in Tables())
        {
            await using var command = new SqlCommand($"SELECT COUNT_BIG(*) FROM {Quote(table)}", connection);
            command.Transaction = (SqlTransaction?)db.Database.CurrentTransaction?.GetDbTransaction();
            counts[table] = (long)(await command.ExecuteScalarAsync(ct))!;
        }
        return counts;
    }

    public async Task<List<JsonObject>> ReadTableAsync(string table, CancellationToken ct = default)
    {
        if (!Tables().Contains(table)) throw new ArgumentException($"Unknown table {table}", nameof(table));
        var connection = await OpenAsync(ct);
        await using var command = new SqlCommand($"SELECT * FROM {Quote(table)}", connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var rows = new List<JsonObject>();
        while (await reader.ReadAsync(ct))
        {
            var row = new JsonObject();
            for (var i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : ToJson(reader.GetValue(i), reader.GetDataTypeName(i));
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>A database value as plain JSON: dates as YYYY-MM-DD, date-times as YYYY-MM-DD HH:MM:SS, binary as base64.</summary>
    private static JsonNode? ToJson(object value, string type) => value switch
    {
        DateTime d when type.Equals("date", StringComparison.OrdinalIgnoreCase) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        DateTimeOffset d => d.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        TimeSpan t => t.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture),
        byte[] b => Convert.ToBase64String(b),
        Guid g => g.ToString(),
        bool b => b,
        byte n => n,
        short n => n,
        int n => n,
        long n => n,
        decimal n => n,
        double n => n,
        float n => n,
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };

    public async Task<HashSet<string>> ColumnsAsync(string table, CancellationToken ct = default) =>
        (await ColumnInfoAsync(await OpenAsync(ct), null, table, ct)).Select(c => c.Name).ToHashSet();

    private static async Task<List<ColumnInfo>> ColumnInfoAsync(SqlConnection connection, SqlTransaction? transaction, string table, CancellationToken ct)
    {
        const string sql = """
            SELECT c.name, t.name, CAST(CASE WHEN c.is_computed = 1 OR t.name = 'timestamp' THEN 0 ELSE 1 END AS bit)
            FROM sys.columns c
            JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(@table)
            ORDER BY c.column_id
            """;
        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@table", $"dbo.{Quote(table)}");
        await using var reader = await command.ExecuteReaderAsync(ct);
        var columns = new List<ColumnInfo>();
        while (await reader.ReadAsync(ct)) columns.Add(new ColumnInfo(reader.GetString(0), reader.GetString(1), reader.GetBoolean(2)));
        return columns;
    }

    public async Task<int> ReplaceAllAsync(IReadOnlyDictionary<string, List<JsonObject>> tables, CancellationToken ct = default)
    {
        var connection = await OpenAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var transaction = (SqlTransaction)tx.GetDbTransaction();
        var all = Tables();

        async Task ExecAsync(string sql)
        {
            await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 0 };
            await command.ExecuteNonQueryAsync(ct);
        }

        foreach (var table in all) await ExecAsync($"ALTER TABLE {Quote(table)} NOCHECK CONSTRAINT ALL");
        foreach (var table in all) await ExecAsync($"DELETE FROM {Quote(table)}");

        var inserted = 0;
        foreach (var (table, rows) in tables)
        {
            if (rows.Count == 0) continue;
            var columns = (await ColumnInfoAsync(connection, transaction, table, ct)).Where(c => c.Writable).ToList();
            var data = new DataTable();
            foreach (var c in columns) data.Columns.Add(c.Name, typeof(object));
            foreach (var row in rows)
            {
                var values = new object[columns.Count];
                for (var i = 0; i < columns.Count; i++)
                    values[i] = row.TryGetPropertyValue(columns[i].Name, out var node) ? FromJson(node, columns[i], table) : DBNull.Value;
                data.Rows.Add(values);
            }

            using var bulk = new SqlBulkCopy(connection, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls, transaction)
            {
                DestinationTableName = $"dbo.{Quote(table)}",
                BatchSize = 500,
                BulkCopyTimeout = 0,
            };
            foreach (var c in columns) bulk.ColumnMappings.Add(c.Name, c.Name);
            await bulk.WriteToServerAsync(data, ct);
            inserted += rows.Count;
        }

        // Back on, without re-checking the restored rows (as MySQL's FOREIGN_KEY_CHECKS = 1 does).
        foreach (var table in all) await ExecAsync($"ALTER TABLE {Quote(table)} CHECK CONSTRAINT ALL");
        await tx.CommitAsync(ct);
        return inserted;
    }

    /// <summary>A backup's JSON value as the column's database type; a value that does not fit refuses the restore (400).</summary>
    private static object FromJson(JsonNode? node, ColumnInfo column, string table)
    {
        if (node is null) return DBNull.Value;
        try
        {
            if (node is not JsonValue v) return node.ToJsonString();
            var kind = v.GetValueKind();
            if (kind == JsonValueKind.Null) return DBNull.Value;
            var text = kind == JsonValueKind.String ? v.GetValue<string>() : v.ToJsonString();
            var inv = CultureInfo.InvariantCulture;
            return column.Type.ToLowerInvariant() switch
            {
                "bit" => kind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => text is "1" or "true",
                },
                "tinyint" => byte.Parse(text, inv),
                "smallint" => short.Parse(text, inv),
                "int" => int.Parse(text, inv),
                "bigint" => long.Parse(text, inv),
                "decimal" or "numeric" or "money" or "smallmoney" => decimal.Parse(text, NumberStyles.Float, inv),
                "float" => double.Parse(text, NumberStyles.Float, inv),
                "real" => float.Parse(text, NumberStyles.Float, inv),
                "date" or "datetime" or "datetime2" or "smalldatetime" =>
                    DateTime.Parse(text, inv, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal),
                "datetimeoffset" => DateTimeOffset.Parse(text, inv, DateTimeStyles.AssumeUniversal),
                "time" => TimeSpan.Parse(text, inv),
                "uniqueidentifier" => Guid.Parse(text),
                "binary" or "varbinary" or "image" => Convert.FromBase64String(text),
                _ => text,
            };
        }
        catch (FormatException)
        {
            throw HttpException.BadRequest($"Table {table} has a value that does not fit column \"{column.Name}\"");
        }
        catch (OverflowException)
        {
            throw HttpException.BadRequest($"Table {table} has a value that does not fit column \"{column.Name}\"");
        }
    }
}
