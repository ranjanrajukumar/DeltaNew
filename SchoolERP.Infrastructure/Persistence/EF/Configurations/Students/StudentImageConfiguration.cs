using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Infrastructure.Persistence.Configurations;

/// <summary>tblStudentImage: student and applicant pictures and documents, the bytes in Picture.</summary>
internal sealed class StudentImageConfiguration : IEntityTypeConfiguration<StudentImage>
{
    public void Configure(EntityTypeBuilder<StudentImage> builder)
    {
        builder.ToTable("tblStudentImage");
        builder.ConfigureAudit();
        builder.HasQueryFilter(e => !e.Delstatus);
        builder.HasKey(e => e.IdCode);
        builder.Property(e => e.IdCode).HasColumnName("IdCode").UseIdentityColumn();
        builder.Property(e => e.StudentId).HasColumnName("StudentId");
        builder.Property(e => e.Picture).HasColumnName("Picture").HasColumnType("image").IsRequired();
        builder.Property(e => e.UploadedOn).HasColumnName("UploadedOn").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(e => e.UploadedBy).HasColumnName("UploadedBy").HasColumnType("nvarchar(100)").HasMaxLength(100);
        builder.Property(e => e.MasterId).HasColumnName("MasterId");
        builder.Property(e => e.Category).HasColumnName("Category").HasColumnType("nvarchar(160)").HasMaxLength(160).IsRequired();
        builder.Property(e => e.FormName).HasColumnName("FormName").HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
        builder.HasIndex(e => new { e.FormName, e.StudentId, e.Category }).HasDatabaseName("ix_student_image_owner");
    }
}
