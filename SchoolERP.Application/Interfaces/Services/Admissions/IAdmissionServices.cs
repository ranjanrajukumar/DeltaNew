using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Admissions;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>A family's registration choices (electives, activities, transport, hostel, fee group) and what they cost.</summary>
public interface IAdmissionChoices
{
    /// <summary>Checks the choices against the class applied for; returns the clean copy that is stored.</summary>
    Task<JsonObject> CleanAsync(AdmissionChoicesDto? input, int? classId, CancellationToken ct = default);

    /// <summary>Makes the choices real for the new student; returns what the school still has to do.</summary>
    Task<List<string>> ApplyAsync(Admission admission, int studentId, CancellationToken ct = default);

    /// <summary>What would be billed at enrolment: { items, oneTime, monthly }.</summary>
    Task<object> FeePreviewAsync(int? classId, AdmissionChoicesDto? choices, CancellationToken ct = default);

    /// <summary>The choices as readable names, their cost, and (once enrolled) the student's fees.</summary>
    Task<object> DescribeAsync(Admission admission, CancellationToken ct = default);
}

/// <summary>Admission records, status moves, enrolment, tests/interviews/offers and summaries (admissions.service.js, admissionSteps.service.js, applications.service.js).</summary>
public interface IAdmissionsService
{
    Task<List<JsonObject>> ListAsync(string? status, CancellationToken ct = default);
    Task<int> CreateAsync(AdmissionFormRequestDto form, CancellationToken ct = default);
    Task UpdateAsync(int id, AdmissionFormRequestDto form, CancellationToken ct = default);
    Task ChangeStatusAsync(int id, string? status, CancellationToken ct = default);
    Task<JsonObject> EnrollAsync(int id, AdmissionEnrollRequestDto request, string? byName, CancellationToken ct = default);
    Task<JsonObject> TransferStudentAsync(int studentId, CancellationToken ct = default);

    Task SetTestAsync(int id, AdmissionTestRequestDto request, CancellationToken ct = default);
    Task ClearTestAsync(int id, CancellationToken ct = default);
    Task SetInterviewAsync(int id, AdmissionInterviewRequestDto request, CancellationToken ct = default);
    Task ClearInterviewAsync(int id, CancellationToken ct = default);
    Task SetOfferExpiryAsync(int id, AdmissionOfferRequestDto request, CancellationToken ct = default);
    Task<List<object>> TestsAsync(CancellationToken ct = default);
    Task<List<object>> InterviewsAsync(CancellationToken ct = default);
    Task<List<object>> OffersAsync(CancellationToken ct = default);
    Task<object> SummaryAsync(CancellationToken ct = default);

    /// <summary>One page of applications: tab, q, classId, academicYear, page, pageSize.</summary>
    Task<object> ApplicationsAsync(IReadOnlyDictionary<string, string?> query, CancellationToken ct = default);
    Task<object> ApplicationSummaryAsync(CancellationToken ct = default);

    /// <summary>Classes for the public enquiry form: [{ id, label }].</summary>
    Task<List<object>> PublicClassesAsync(CancellationToken ct = default);

    /// <summary>The school website's enquiry form (no login).</summary>
    Task PublicApplyAsync(AdmissionFormRequestDto form, CancellationToken ct = default);
}

/// <summary>The enquiry desk: list, form, follow-ups, delete/restore (enquiries.service.js).</summary>
public interface IEnquiriesService
{
    Task<object> ListAsync(IReadOnlyDictionary<string, string?> query, CancellationToken ct = default);
    Task<object> SummaryAsync(CancellationToken ct = default);
    /// <summary>Saves a new enquiry; returns its id and the enquiry number it was given.</summary>
    Task<(int Id, string EnquiryNo)> CreateAsync(AdmissionFormRequestDto form, CancellationToken ct = default);
    Task<JsonObject> TransferToRegistrationAsync(int id, CancellationToken ct = default);
    Task<JsonObject> TransferManyToRegistrationAsync(IReadOnlyList<int>? ids, CancellationToken ct = default);
    Task<JsonObject> GetAsync(int id, CancellationToken ct = default);
    Task UpdateAsync(int id, AdmissionFormRequestDto form, CancellationToken ct = default);
    Task PlanFollowUpAsync(int id, EnquiryFollowUpRequestDto request, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, string? byName, CancellationToken ct = default);
    Task RestoreAsync(int id, CancellationToken ct = default);
    Task PurgeAsync(int id, CancellationToken ct = default);
}

/// <summary>The student application form: drafts, submit, documents (applicationForm.service.js).</summary>
public interface IApplicationFormService
{
    Task<JsonObject> GetAsync(int id, CancellationToken ct = default);
    Task<int> SaveDraftAsync(int? id, AdmissionFormRequestDto form, CancellationToken ct = default);
    Task<object> SubmitAsync(int id, AdmissionFormRequestDto form, CancellationToken ct = default);
    Task<object> AddDocumentAsync(int id, byte[] bytes, string? name, string? title, string? byName, CancellationToken ct = default);
    Task<FilesService.Download> ReadDocumentAsync(int id, int docId, CancellationToken ct = default);
    Task RemoveDocumentAsync(int id, int docId, CancellationToken ct = default);

    /// <summary>After enrolment: the application's documents and photos become the student's. Returns what could not be copied.</summary>
    Task<List<string>> CarryOverToStudentAsync(int admissionId, int studentId, string? byName, CancellationToken ct = default);
}
