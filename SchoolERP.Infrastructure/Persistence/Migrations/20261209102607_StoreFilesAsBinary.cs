using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <summary>
/// Student pictures and documents keep their bytes as binary instead of base64 text: photos.data, student_files.data and
/// application_documents.data become varbinary(max). Every stored file is decoded into the new column, so nothing is lost
/// (and the files take about a quarter less space). Down encodes them back to base64.
/// </summary>
public partial class StoreFilesAsBinary : Migration
{
    private static readonly (string Table, bool Required)[] Tables =
    [
        ("photos", true),
        ("student_files", false),
        ("application_documents", true),
    ];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var (table, required) in Tables)
        {
            migrationBuilder.Sql($"ALTER TABLE [{table}] ADD [data_bin] varbinary(max) NULL;");
            // base64 text -> bytes
            migrationBuilder.Sql($@"UPDATE [{table}] SET [data_bin] = CAST(N'' AS XML).value('xs:base64Binary(sql:column(""data""))', 'varbinary(max)') WHERE [data] IS NOT NULL;");
            migrationBuilder.Sql($"ALTER TABLE [{table}] DROP COLUMN [data];");
            migrationBuilder.Sql($"EXEC sp_rename N'[{table}].[data_bin]', N'data', N'COLUMN';");
            if (required) migrationBuilder.Sql($"ALTER TABLE [{table}] ALTER COLUMN [data] varbinary(max) NOT NULL;");
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var (table, required) in Tables)
        {
            migrationBuilder.Sql($"ALTER TABLE [{table}] ADD [data_text] nvarchar(max) NULL;");
            // bytes -> base64 text
            migrationBuilder.Sql($@"UPDATE [{table}] SET [data_text] = CAST(N'' AS XML).value('xs:base64Binary(sql:column(""data""))', 'nvarchar(max)') WHERE [data] IS NOT NULL;");
            migrationBuilder.Sql($"ALTER TABLE [{table}] DROP COLUMN [data];");
            migrationBuilder.Sql($"EXEC sp_rename N'[{table}].[data_text]', N'data', N'COLUMN';");
            if (required) migrationBuilder.Sql($"ALTER TABLE [{table}] ALTER COLUMN [data] nvarchar(max) NOT NULL;");
        }
    }
}
