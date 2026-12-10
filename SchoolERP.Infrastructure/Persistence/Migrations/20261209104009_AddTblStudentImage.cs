using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolERP.Infrastructure.Persistence.Migrations;

/// <summary>
/// tblStudentImage: one table for every picture and document of a student or applicant, the bytes in Picture (image).
/// FormName "Student" points StudentId at students.id, "Admission" at admissions.id (enquiries and applications).
/// The files already saved are copied in: student and applicant photos and signatures from photos, student documents from
/// student_files, application documents from application_documents. Those tables are left as they were.
/// </summary>
public partial class AddTblStudentImage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tblStudentImage",
            columns: table => new
            {
                IdCode = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StudentId = table.Column<int>(type: "int", nullable: false),
                Picture = table.Column<byte[]>(type: "image", nullable: false),
                UploadedOn = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                UploadedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                MasterId = table.Column<int>(type: "int", nullable: true),
                Category = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                FormName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tblStudentImage", x => x.IdCode);
            });

        migrationBuilder.CreateIndex(
            name: "ix_student_image_owner",
            table: "tblStudentImage",
            columns: new[] { "FormName", "StudentId", "Category" });

        // pictures: photo owner -> (form, category)
        migrationBuilder.Sql(@"
INSERT INTO tblStudentImage (StudentId, Picture, UploadedOn, UploadedBy, MasterId, Category, FormName)
SELECT p.entity_id, CAST(p.data AS varbinary(max)), COALESCE(p.updated_at, p.created_at, SYSUTCDATETIME()), p.uploaded_by_name, NULL, k.category, k.form
FROM photos p
INNER JOIN (VALUES
 (N'student', N'Student', N'Photo'), (N'student_sign', N'Student', N'Signature'), (N'student_thumb', N'Student', N'Thumb impression'),
 (N'father_photo', N'Student', N'Father photo'), (N'father_sign', N'Student', N'Father signature'),
 (N'mother_photo', N'Student', N'Mother photo'), (N'mother_sign', N'Student', N'Mother signature'),
 (N'enquiry', N'Admission', N'Photo'), (N'adm_student_sign', N'Admission', N'Signature'), (N'adm_student_thumb', N'Admission', N'Thumb impression'),
 (N'adm_father_photo', N'Admission', N'Father photo'), (N'adm_father_sign', N'Admission', N'Father signature'),
 (N'adm_mother_photo', N'Admission', N'Mother photo'), (N'adm_mother_sign', N'Admission', N'Mother signature')
) k (entity, form, category) ON k.entity = p.entity;");

        // student photos and documents (rows whose file is still only on disk cannot be copied here)
        migrationBuilder.Sql(@"
INSERT INTO tblStudentImage (StudentId, Picture, UploadedOn, UploadedBy, MasterId, Category, FormName)
SELECT f.student_id, f.data, f.created_at, f.uploaded_by_name,
       CASE WHEN f.kind = N'photo' THEN NULL ELSE (SELECT TOP 1 m.id FROM master_student_documents m WHERE m.name = f.title AND m.delstatus = 0) END,
       CASE WHEN f.kind = N'photo' THEN N'Photo' ELSE LEFT(f.title, 160) END, N'Student'
FROM student_files f
WHERE f.data IS NOT NULL AND f.delstatus = 0
  AND NOT (f.kind = N'photo' AND EXISTS (SELECT 1 FROM tblStudentImage i WHERE i.FormName = N'Student' AND i.StudentId = f.student_id AND i.Category = N'Photo'));");

        // application documents: the slot title, else the file name without its extension
        migrationBuilder.Sql(@"
INSERT INTO tblStudentImage (StudentId, Picture, UploadedOn, UploadedBy, MasterId, Category, FormName)
SELECT d.admission_id, d.data, d.created_at, d.uploaded_by_name,
       (SELECT TOP 1 m.id FROM master_application_documents m WHERE m.name = d.title AND m.delstatus = 0),
       LEFT(COALESCE(NULLIF(LTRIM(RTRIM(d.title)), N''),
            CASE WHEN CHARINDEX(N'.', d.original_name) > 1 THEN LEFT(d.original_name, LEN(d.original_name) - CHARINDEX(N'.', REVERSE(d.original_name))) ELSE d.original_name END), 160),
       N'Admission'
FROM application_documents d
WHERE d.delstatus = 0;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tblStudentImage");
    }
}
