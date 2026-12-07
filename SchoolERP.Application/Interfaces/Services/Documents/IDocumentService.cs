using SchoolERP.Contracts.DTOs.Documents;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Certificates (documents.service.js): bonafide, transfer, character and fee certificates are requested, issued with a frozen
/// snapshot and a number (or rejected), and printed; plus student and staff ID cards.
/// </summary>
public interface IDocumentService
{
    Task<List<DocumentResponseDto>> ListAsync(string? status, string? type, int? studentId, CancellationToken ct = default);

    /// <summary>A new request by the signed-in user; <paramref name="requestedByRole"/> is staff, parent or student.</summary>
    Task<int> CreateAsync(DocumentRequestDto request, string requestedByRole, CancellationToken ct = default);

    /// <summary>Issues a request; a transfer certificate also marks the student inactive.</summary>
    Task<CertificateIssuedDto> IssueAsync(int id, DocumentIssueRequestDto request, CancellationToken ct = default);
    Task RejectAsync(int id, string? remarks, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Everything needed to print an issued certificate (only the student's own, when <paramref name="studentId"/> is given).</summary>
    Task<PrintableCertificateDto> PrintableAsync(int id, int? studentId = null, CancellationToken ct = default);

    Task<IdCardsDto<StudentIdCardDto>> IdCardsAsync(int? classId, int? studentId, CancellationToken ct = default);
    Task<IdCardsDto<StaffIdCardDto>> StaffIdCardsAsync(int? staffId, int? departmentId, CancellationToken ct = default);
}
