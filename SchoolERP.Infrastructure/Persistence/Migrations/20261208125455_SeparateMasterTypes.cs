using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <summary>
/// Moves the master lists into their own table: master_types holds one row per list, and master_items points at it through
/// type_id instead of carrying the list's name in a text column. Every existing option keeps its list.
/// </summary>
public partial class SeparateMasterTypes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "master_types",
            columns: table => new
            {
                id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                key = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                documents = table.Column<bool>(type: "bit", nullable: false),
                is_system = table.Column<bool>(type: "bit", nullable: false),
                sort_order = table.Column<int>(type: "int", nullable: false, defaultValueSql: "0"),
                authadd = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                authedit = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                authdel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                addondt = table.Column<DateTime>(type: "datetime2", nullable: true),
                editondt = table.Column<DateTime>(type: "datetime2", nullable: true),
                delondt = table.Column<DateTime>(type: "datetime2", nullable: true),
                delstatus = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_master_types", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "uq_master_type_key",
            table: "master_types",
            column: "key",
            unique: true);

        // the built-in lists the forms use (kept in step with MastersService.BuiltIn; the app adds any missing one on start)
        migrationBuilder.Sql(@"
INSERT INTO master_types ([key], label, documents, is_system, sort_order, authadd, addondt, delstatus) VALUES
 (N'religion', N'Religion', 0, 1, 1, N'system', SYSUTCDATETIME(), 0),
 (N'category', N'Category', 0, 1, 2, N'system', SYSUTCDATETIME(), 0),
 (N'nationality', N'Nationality', 0, 1, 3, N'system', SYSUTCDATETIME(), 0),
 (N'mother_tongue', N'Mother tongue', 0, 1, 4, N'system', SYSUTCDATETIME(), 0),
 (N'state', N'State / UT', 0, 1, 5, N'system', SYSUTCDATETIME(), 0),
 (N'relation', N'Relation', 0, 1, 6, N'system', SYSUTCDATETIME(), 0),
 (N'occupation', N'Occupation', 0, 1, 7, N'system', SYSUTCDATETIME(), 0),
 (N'qualification', N'Qualification', 0, 1, 8, N'system', SYSUTCDATETIME(), 0),
 (N'application_document', N'Application documents', 1, 1, 9, N'system', SYSUTCDATETIME(), 0),
 (N'student_document', N'Student documents', 1, 1, 10, N'system', SYSUTCDATETIME(), 0),
 (N'staff_document', N'Staff documents', 1, 1, 11, N'system', SYSUTCDATETIME(), 0),
 (N'marital_status', N'Marital status', 0, 1, 12, N'system', SYSUTCDATETIME(), 0);");

        // any other list a database already holds options for becomes a list of the school's own, named after its key
        migrationBuilder.Sql(@"
INSERT INTO master_types ([key], label, documents, is_system, sort_order, authadd, addondt, delstatus)
SELECT t.[type], t.[type], 0, 0, 100 + ROW_NUMBER() OVER (ORDER BY t.[type]), N'system', SYSUTCDATETIME(), 0
FROM (SELECT DISTINCT [type] FROM master_items) t
WHERE NOT EXISTS (SELECT 1 FROM master_types mt WHERE mt.[key] = t.[type]);");

        migrationBuilder.AddColumn<int>(
            name: "type_id",
            table: "master_items",
            type: "int",
            nullable: true);

        migrationBuilder.Sql(@"
UPDATE mi SET mi.type_id = mt.id
FROM master_items mi INNER JOIN master_types mt ON mt.[key] = mi.[type];");

        migrationBuilder.AlterColumn<int>(
            name: "type_id",
            table: "master_items",
            type: "int",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int",
            oldNullable: true);

        migrationBuilder.DropIndex(
            name: "uq_master_item",
            table: "master_items");

        migrationBuilder.DropColumn(
            name: "type",
            table: "master_items");

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_items",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_master_items_master_types_type_id",
            table: "master_items",
            column: "type_id",
            principalTable: "master_types",
            principalColumn: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "type",
            table: "master_items",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        migrationBuilder.Sql(@"
UPDATE mi SET mi.[type] = mt.[key]
FROM master_items mi INNER JOIN master_types mt ON mt.id = mi.type_id;");

        migrationBuilder.AlterColumn<string>(
            name: "type",
            table: "master_items",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(30)",
            oldMaxLength: 30,
            oldNullable: true);

        migrationBuilder.DropForeignKey(
            name: "FK_master_items_master_types_type_id",
            table: "master_items");

        migrationBuilder.DropIndex(
            name: "uq_master_item",
            table: "master_items");

        migrationBuilder.DropColumn(
            name: "type_id",
            table: "master_items");

        migrationBuilder.DropTable(
            name: "master_types");

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_items",
            columns: new[] { "type", "name" },
            unique: true);
    }
}
