using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddEnquiryNo : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "enquiry_no",
            table: "admissions",
            type: "nvarchar(40)",
            maxLength: 40,
            nullable: true);

        // Existing records keep the number they were already shown with: ENQ-{year created}-{id, at least 4 digits}.
        migrationBuilder.Sql(
            "UPDATE admissions SET enquiry_no = CONCAT(N'ENQ-', YEAR(created_at), N'-', FORMAT(id, '0000')) WHERE enquiry_no IS NULL;");

        migrationBuilder.CreateIndex(
            name: "UX_admissions_enquiry_no",
            table: "admissions",
            column: "enquiry_no",
            unique: true,
            filter: "[enquiry_no] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "UX_admissions_enquiry_no",
            table: "admissions");

        migrationBuilder.DropColumn(
            name: "enquiry_no",
            table: "admissions");
    }
}
