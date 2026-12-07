using System.Text.Json.Serialization;
using SchoolERP.Contracts.DTOs.Exams;

namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>
/// A course (create, or a partial update of what was sent). Tags are a list of names from the LMS tag master; the banner is a
/// PNG, JPG or WebP data URL, and a null sent for it clears it (read as '').
/// </summary>
public sealed record LmsCourseRequestDto
{
    public int? ClassId { get; init; }
    public int? SubjectId { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public List<string?>? Tags { get; init; }

    [JsonConverter(typeof(SentNullAsBlankConverter))]
    public string? BannerImage { get; init; }

    public bool? CertificateEnabled { get; init; }
    public bool? Published { get; init; }
}
