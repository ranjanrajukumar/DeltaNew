using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives each built-in master list a table of its own (master_religions, master_categories, ...) and leaves master_items to the
/// lists a school added. Every option keeps its id: ids now come from the shared sequence master_item_ids, which starts after
/// the highest existing id, so an id still names one option across all these tables. Deleted options move with their list.
/// </summary>
public partial class SeparateMasterTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateSequence(
            name: "master_item_ids");

        // new ids follow on from the ids options already have
        migrationBuilder.Sql(@"
DECLARE @next bigint = (SELECT ISNULL(MAX(id), 0) + 1 FROM [master_items]);
DECLARE @sql nvarchar(200) = N'ALTER SEQUENCE [master_item_ids] RESTART WITH ' + CAST(@next AS nvarchar(20));
EXEC sp_executesql @sql;");

        migrationBuilder.CreateTable(
            name: "master_application_documents",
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
                table.PrimaryKey("PK_master_application_documents", x => x.id);
                table.ForeignKey(
                    name: "FK_master_application_documents_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_categories",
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
                table.PrimaryKey("PK_master_categories", x => x.id);
                table.ForeignKey(
                    name: "FK_master_categories_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_marital_statuses",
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
                table.PrimaryKey("PK_master_marital_statuses", x => x.id);
                table.ForeignKey(
                    name: "FK_master_marital_statuses_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_mother_tongues",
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
                table.PrimaryKey("PK_master_mother_tongues", x => x.id);
                table.ForeignKey(
                    name: "FK_master_mother_tongues_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_nationalities",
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
                table.PrimaryKey("PK_master_nationalities", x => x.id);
                table.ForeignKey(
                    name: "FK_master_nationalities_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_occupations",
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
                table.PrimaryKey("PK_master_occupations", x => x.id);
                table.ForeignKey(
                    name: "FK_master_occupations_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_qualifications",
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
                table.PrimaryKey("PK_master_qualifications", x => x.id);
                table.ForeignKey(
                    name: "FK_master_qualifications_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_relations",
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
                table.PrimaryKey("PK_master_relations", x => x.id);
                table.ForeignKey(
                    name: "FK_master_relations_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_religions",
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
                table.PrimaryKey("PK_master_religions", x => x.id);
                table.ForeignKey(
                    name: "FK_master_religions_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_staff_documents",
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
                table.PrimaryKey("PK_master_staff_documents", x => x.id);
                table.ForeignKey(
                    name: "FK_master_staff_documents_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_states",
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
                table.PrimaryKey("PK_master_states", x => x.id);
                table.ForeignKey(
                    name: "FK_master_states_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateTable(
            name: "master_student_documents",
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
                table.PrimaryKey("PK_master_student_documents", x => x.id);
                table.ForeignKey(
                    name: "FK_master_student_documents_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_application_documents",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_categories",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_marital_statuses",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_mother_tongues",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_nationalities",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_occupations",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_qualifications",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_relations",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_religions",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_staff_documents",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_states",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_student_documents",
            columns: new[] { "type_id", "name" },
            unique: true);

        // master_items' id is an IDENTITY column, which SQL Server cannot change in place: set the table aside and rebuild it
        migrationBuilder.DropForeignKey(
            name: "FK_master_items_master_types_type_id",
            table: "master_items");

        migrationBuilder.DropIndex(
            name: "uq_master_item",
            table: "master_items");

        migrationBuilder.DropPrimaryKey(
            name: "PK_master_items",
            table: "master_items");

        migrationBuilder.RenameTable(
            name: "master_items",
            newName: "master_items_old");

        migrationBuilder.CreateTable(
            name: "master_items",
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
                table.PrimaryKey("PK_master_items", x => x.id);
                table.ForeignKey(
                    name: "FK_master_items_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_items",
            columns: new[] { "type_id", "name" },
            unique: true);

        // each built-in list's options (deleted ones too) move to its own table; every other list's stay in master_items
        migrationBuilder.Sql(@"
INSERT INTO [master_religions] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'religion';
INSERT INTO [master_categories] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'category';
INSERT INTO [master_nationalities] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'nationality';
INSERT INTO [master_mother_tongues] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'mother_tongue';
INSERT INTO [master_states] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'state';
INSERT INTO [master_relations] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'relation';
INSERT INTO [master_occupations] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'occupation';
INSERT INTO [master_qualifications] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'qualification';
INSERT INTO [master_application_documents] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'application_document';
INSERT INTO [master_student_documents] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'student_document';
INSERT INTO [master_staff_documents] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'staff_document';
INSERT INTO [master_marital_statuses] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] = N'marital_status';
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus)
SELECT mi.id, mi.type_id, mi.name, mi.required, mi.active, mi.sort_order, mi.authadd, mi.authedit, mi.authdel, mi.addondt, mi.editondt, mi.delondt, mi.delstatus FROM [master_items_old] mi INNER JOIN [master_types] mt ON mt.id = mi.type_id WHERE mt.[key] NOT IN (N'religion', N'category', N'nationality', N'mother_tongue', N'state', N'relation', N'occupation', N'qualification', N'application_document', N'student_document', N'staff_document', N'marital_status');");

        migrationBuilder.DropTable(
            name: "master_items_old");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // back to one master_items table with an IDENTITY id, every option keeping its id
        migrationBuilder.DropForeignKey(
            name: "FK_master_items_master_types_type_id",
            table: "master_items");

        migrationBuilder.DropIndex(
            name: "uq_master_item",
            table: "master_items");

        migrationBuilder.DropPrimaryKey(
            name: "PK_master_items",
            table: "master_items");

        migrationBuilder.RenameTable(
            name: "master_items",
            newName: "master_items_tpc");

        migrationBuilder.CreateTable(
            name: "master_items",
            columns: table => new
            {
                id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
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
                table.PrimaryKey("PK_master_items", x => x.id);
                table.ForeignKey(
                    name: "FK_master_items_master_types_type_id",
                    column: x => x.type_id,
                    principalTable: "master_types",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "uq_master_item",
            table: "master_items",
            columns: new[] { "type_id", "name" },
            unique: true);

        migrationBuilder.Sql(@"
SET IDENTITY_INSERT [master_items] ON;
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_items_tpc];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_religions];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_categories];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_nationalities];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_mother_tongues];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_states];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_relations];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_occupations];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_qualifications];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_application_documents];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_student_documents];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_staff_documents];
INSERT INTO [master_items] (id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus) SELECT id, type_id, name, required, active, sort_order, authadd, authedit, authdel, addondt, editondt, delondt, delstatus FROM [master_marital_statuses];
SET IDENTITY_INSERT [master_items] OFF;");

        migrationBuilder.DropTable(
            name: "master_items_tpc");

        migrationBuilder.DropTable(
            name: "master_religions");

        migrationBuilder.DropTable(
            name: "master_categories");

        migrationBuilder.DropTable(
            name: "master_nationalities");

        migrationBuilder.DropTable(
            name: "master_mother_tongues");

        migrationBuilder.DropTable(
            name: "master_states");

        migrationBuilder.DropTable(
            name: "master_relations");

        migrationBuilder.DropTable(
            name: "master_occupations");

        migrationBuilder.DropTable(
            name: "master_qualifications");

        migrationBuilder.DropTable(
            name: "master_application_documents");

        migrationBuilder.DropTable(
            name: "master_student_documents");

        migrationBuilder.DropTable(
            name: "master_staff_documents");

        migrationBuilder.DropTable(
            name: "master_marital_statuses");

        migrationBuilder.DropSequence(
            name: "master_item_ids");
    }
}
