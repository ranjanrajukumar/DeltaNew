using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <summary>tblStudentImage gets the seven audit columns every table has (authadd ... delstatus); existing rows take their uploader and upload time as created-by / created-on.</summary>
public partial class StudentImageAuditColumns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "addondt",
            table: "tblStudentImage",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "authadd",
            table: "tblStudentImage",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "authdel",
            table: "tblStudentImage",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "authedit",
            table: "tblStudentImage",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "delondt",
            table: "tblStudentImage",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "delstatus",
            table: "tblStudentImage",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTime>(
            name: "editondt",
            table: "tblStudentImage",
            type: "datetime2",
            nullable: true);

        migrationBuilder.Sql("UPDATE tblStudentImage SET authadd = UploadedBy, addondt = UploadedOn WHERE authadd IS NULL;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "addondt",
            table: "tblStudentImage");

        migrationBuilder.DropColumn(
            name: "authadd",
            table: "tblStudentImage");

        migrationBuilder.DropColumn(
            name: "authdel",
            table: "tblStudentImage");

        migrationBuilder.DropColumn(
            name: "authedit",
            table: "tblStudentImage");

        migrationBuilder.DropColumn(
            name: "delondt",
            table: "tblStudentImage");

        migrationBuilder.DropColumn(
            name: "delstatus",
            table: "tblStudentImage");

        migrationBuilder.DropColumn(
            name: "editondt",
            table: "tblStudentImage");
    }
}
