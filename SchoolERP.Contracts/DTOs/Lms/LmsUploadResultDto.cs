namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>{ ok, attachmentName, size } after a file upload.</summary>
public sealed record LmsUploadResultDto(bool Ok, string AttachmentName, int Size);
