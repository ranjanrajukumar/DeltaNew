using SchoolERP.Domain.Common;

namespace SchoolERP.Domain.Entities;

/// <summary>
/// Table <c>tblStudentImage</c>: every picture and document that belongs to a student or to an applicant (enquiry / application),
/// with the file's bytes in <see cref="Picture"/>. <see cref="FormName"/> says which record <see cref="StudentId"/> points at:
/// "Student" (students.id) or "Admission" (admissions.id, for enquiries and applications). <see cref="Category"/> is what the
/// file is: a picture kind (see <see cref="StudentImages.PictureCategories"/>) or a document's name, and <see cref="MasterId"/>
/// the document's entry in Master data (Application documents / Student documents) when it is one of those.
/// It carries the seven audit columns (authadd ... delstatus): a delete only marks the row deleted.
/// </summary>
public class StudentImage : AuditableEntity
{
    public int IdCode { get; set; }
    public int StudentId { get; set; }
    public byte[] Picture { get; set; } = null!;
    public DateTime UploadedOn { get; set; }
    public string? UploadedBy { get; set; }
    public int? MasterId { get; set; }
    public string Category { get; set; } = null!;
    public string FormName { get; set; } = null!;
}

/// <summary>The FormName values and picture categories of <see cref="StudentImage"/>.</summary>
public static class StudentImages
{
    public const string StudentForm = "Student";
    public const string AdmissionForm = "Admission";

    public const string Photo = "Photo";

    /// <summary>The pictures a record can have, one of each; any other category is a document.</summary>
    public static readonly string[] PictureCategories =
        [Photo, "Signature", "Thumb impression", "Father photo", "Father signature", "Mother photo", "Mother signature"];

    /// <summary>The photo owners of /api/photos/{entity}/{id} kept in this table, as (form, category).</summary>
    public static readonly IReadOnlyDictionary<string, (string Form, string Category)> PhotoKinds = new Dictionary<string, (string, string)>
    {
        ["student"] = (StudentForm, Photo),
        ["student_sign"] = (StudentForm, "Signature"),
        ["student_thumb"] = (StudentForm, "Thumb impression"),
        ["father_photo"] = (StudentForm, "Father photo"),
        ["father_sign"] = (StudentForm, "Father signature"),
        ["mother_photo"] = (StudentForm, "Mother photo"),
        ["mother_sign"] = (StudentForm, "Mother signature"),
        ["enquiry"] = (AdmissionForm, Photo),
        ["adm_student_sign"] = (AdmissionForm, "Signature"),
        ["adm_student_thumb"] = (AdmissionForm, "Thumb impression"),
        ["adm_father_photo"] = (AdmissionForm, "Father photo"),
        ["adm_father_sign"] = (AdmissionForm, "Father signature"),
        ["adm_mother_photo"] = (AdmissionForm, "Mother photo"),
        ["adm_mother_sign"] = (AdmissionForm, "Mother signature"),
    };

    /// <summary>The file's type from its first bytes (the only kinds uploads accept), for serving it back.</summary>
    public static string MimeOf(byte[] bytes) =>
        bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF ? "image/jpeg"
        : bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 ? "image/png"
        : bytes.Length >= 12 && bytes[0] == 'R' && bytes[1] == 'I' && bytes[8] == 'W' && bytes[9] == 'E' ? "image/webp"
        : bytes.Length >= 4 && bytes[0] == '%' && bytes[1] == 'P' && bytes[2] == 'D' && bytes[3] == 'F' ? "application/pdf"
        : "application/octet-stream";

    /// <summary>A download name: the category plus the extension of its type.</summary>
    public static string FileName(string category, string mime) => category + mime switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "application/pdf" => ".pdf",
        _ => "",
    };
}
