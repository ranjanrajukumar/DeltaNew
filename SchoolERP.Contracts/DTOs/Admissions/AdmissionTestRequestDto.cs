namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>Entrance test: { testDate, testMarks?, testMaxMarks? } (text, so the service gives its own messages).</summary>
public sealed record AdmissionTestRequestDto(string? TestDate, string? TestMarks, string? TestMaxMarks);
