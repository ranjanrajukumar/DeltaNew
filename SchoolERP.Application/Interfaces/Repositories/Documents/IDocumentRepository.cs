using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Certificate requests (document_requests), certificate wording (document_templates) and what ID cards print.</summary>
public interface IDocumentRepository : IRepository<DocumentRequest>
{
    /// <summary>Requests matching the filters with their student, newest first (read-only).</summary>
    Task<List<DocumentRequest>> ListAsync(string? status, string? type, int? studentId, CancellationToken ct = default);

    Task<bool> OpenRequestExistsAsync(int studentId, string type, CancellationToken ct = default);

    /// <summary>The request, tracked under a row lock (inside a transaction).</summary>
    Task<DocumentRequest?> LockAsync(int id, CancellationToken ct = default);

    /// <summary>The student with their class, tracked (a transfer certificate makes them inactive).</summary>
    Task<Student?> StudentWithClassAsync(int id, CancellationToken ct = default);

    /// <summary>The name of the current academic year, or null.</summary>
    Task<string?> CurrentYearAsync(CancellationToken ct = default);

    /// <summary>Every fee of the student: (amount, paid).</summary>
    Task<List<(decimal Amount, decimal Paid)>> FeesAsync(int studentId, CancellationToken ct = default);

    // wording
    Task<List<DocumentTemplate>> TemplatesAsync(CancellationToken ct = default);
    Task<DocumentTemplate?> FindTemplateAsync(string type, CancellationToken ct = default);
    void AddTemplate(DocumentTemplate template);
    void RemoveTemplate(DocumentTemplate template);

    // ID cards
    /// <summary>Active students (optionally one class or one student) with class, by class then first name.</summary>
    Task<List<Student>> CardStudentsAsync(int? classId, int? studentId, CancellationToken ct = default);

    /// <summary>Active staff (optionally one member or one department) with department, by first name.</summary>
    Task<List<Staff>> CardStaffAsync(int? staffId, int? departmentId, CancellationToken ct = default);

    /// <summary>Which of these ids have a photo of the entity kind (student or staff).</summary>
    Task<HashSet<int>> WithPhotoAsync(string entity, IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
