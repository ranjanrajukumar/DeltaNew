using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <summary>
/// Adds the built-in Grade list (table master_grades): the grades the admission forms offer under "Grade applying for", in school
/// order, Nursery to Grade 12. The app's seeder would add them on start too; doing it here fills the list as soon as this runs.
/// </summary>
public partial class AddGradeMaster : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "master_grades",
            columns: table => new
            {
                id = table.Column<int>(type: "int", nullable: false, defaultValueSql: "NEXT VALUE FOR [master_item_ids]"),
                type_id = table.Column<int>(type: "int", nullable: false),
                name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                required = table.Column<bool>(type: "bit", nullable: false),
                active = table.Column<bool>(type: "bit", nullable: false),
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
                table.PrimaryKey("PK_master_grades", x => x.id);
                table.ForeignKey(
                    name: "FK_master_grades_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_grades",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM master_types WHERE [key] = N'grade')
    INSERT INTO master_types ([key], label, documents, is_system, sort_order, authadd, addondt, delstatus)
    VALUES (N'grade', N'Grade', 0, 1, 13, N'system', SYSUTCDATETIME(), 0);

INSERT INTO master_grades (type_id, name, required, active, sort_order, authadd, addondt, delstatus)
SELECT mt.id, g.name, 0, 1, g.sort_order, N'system', SYSUTCDATETIME(), 0
FROM master_types mt CROSS JOIN (VALUES
 (N'Nursery', 1),
 (N'LKG', 2),
 (N'UKG', 3),
 (N'Grade 1', 4),
 (N'Grade 2', 5),
 (N'Grade 3', 6),
 (N'Grade 4', 7),
 (N'Grade 5', 8),
 (N'Grade 6', 9),
 (N'Grade 7', 10),
 (N'Grade 8', 11),
 (N'Grade 9', 12),
 (N'Grade 10', 13),
 (N'Grade 11', 14),
 (N'Grade 12', 15)) g (name, sort_order)
WHERE mt.[key] = N'grade';");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "master_grades");

        migrationBuilder.Sql("DELETE FROM master_types WHERE [key] = N'grade';");
    }
}
