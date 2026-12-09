using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Application.Modules.Files;
using SchoolERP.Contracts.DTOs.Admissions;

namespace SchoolERP.API.Controllers;

/// <summary>/api/admissions: enquiries, the application form, tests, interviews, offers and enrolment (admissions.routes.js; admin).</summary>
[ApiController]
[Route("api/admissions")]
[RequireRole("admin")]
public sealed class AdmissionsController(
    IAdmissionsService admissions, IEnquiriesService enquiries, IApplicationFormService form, IAdmissionChoices choices, ICurrentUser user) : ControllerBase
{
    private Dictionary<string, string?> QueryValues => Request.Query.ToDictionary(q => q.Key, q => (string?)q.Value.ToString());

    // ---- pipeline lists and summaries

    [HttpGet("tests")]
    public async Task<IActionResult> Tests(CancellationToken ct) => Ok(await admissions.TestsAsync(ct));

    [HttpGet("interviews")]
    public async Task<IActionResult> Interviews(CancellationToken ct) => Ok(await admissions.InterviewsAsync(ct));

    [HttpGet("offers")]
    public async Task<IActionResult> Offers(CancellationToken ct) => Ok(await admissions.OffersAsync(ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await admissions.SummaryAsync(ct));

    /// <summary>{ classId, choices } : what would be billed at enrolment, for the application form.</summary>
    [HttpPost("fee-preview")]
    public async Task<IActionResult> FeePreview([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFeePreviewRequestDto? request, CancellationToken ct) =>
        Ok(await choices.FeePreviewAsync(request?.ClassId is { } classId and not 0 ? classId : null, request?.Choices, ct));

    // ---- applications (the student application form)

    [HttpGet("applications/summary")]
    public async Task<IActionResult> ApplicationSummary(CancellationToken ct) => Ok(await admissions.ApplicationSummaryAsync(ct));

    /// <summary>?tab=review|assessment|offer|enrolled|draft&amp;q=&amp;classId=&amp;academicYear=&amp;page=&amp;pageSize=</summary>
    [HttpGet("applications")]
    public async Task<IActionResult> Applications(CancellationToken ct) => Ok(await admissions.ApplicationsAsync(QueryValues, ct));

    [HttpPost("applications")]
    public async Task<IActionResult> CreateDraft([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await form.SaveDraftAsync(null, request.OrEmpty(), ct) });

    [HttpGet("applications/{id:int}")]
    public async Task<IActionResult> Application(int id, CancellationToken ct) => Ok(await form.GetAsync(id, ct));

    [HttpPut("applications/{id:int}")]
    public async Task<IActionResult> SaveDraft(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct)
    {
        await form.SaveDraftAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ ...latest values, consent: true }</summary>
    [HttpPost("applications/{id:int}/submit")]
    public async Task<IActionResult> Submit(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct) =>
        Ok(await form.SubmitAsync(id, request.OrEmpty(), ct));

    /// <summary>?name=&amp;title= with the file as the raw request body.</summary>
    [HttpPost("applications/{id:int}/documents")]
    public async Task<IActionResult> AddDocument(int id, [FromQuery] string? name, [FromQuery] string? title, CancellationToken ct)
    {
        var doc = await form.AddDocumentAsync(id, await Request.ReadBodyAsync(FilesService.MaxBytes, ct), name, title, user.Name, ct);
        var json = JsonDefaults.ToJsonObject(doc);
        HttpContext.AuditAs(new { name = json["name"]?.ToString(), size = json["size"]?.GetValue<int>() }); // audit the details, not the file
        return StatusCode(201, doc);
    }

    [HttpGet("applications/{id:int}/documents/{docId:int}")]
    public async Task<IResult> ReadDocument(int id, int docId, CancellationToken ct) =>
        RawUpload.File(Response, await form.ReadDocumentAsync(id, docId, ct), "private, no-cache");

    [HttpDelete("applications/{id:int}/documents/{docId:int}")]
    public async Task<IActionResult> RemoveDocument(int id, int docId, CancellationToken ct)
    {
        await form.RemoveDocumentAsync(id, docId, ct);
        return Ok(new { ok = true });
    }

    // ---- enquiries

    [HttpGet("enquiries/summary")]
    public async Task<IActionResult> EnquirySummary(CancellationToken ct) => Ok(await enquiries.SummaryAsync(ct));

    /// <summary>?tab=new|followup|converted|deleted&amp;q=&amp;classId=&amp;stage=&amp;source=&amp;from=&amp;to=&amp;visit=&amp;page=&amp;pageSize=</summary>
    [HttpGet("enquiries")]
    public async Task<IActionResult> Enquiries(CancellationToken ct) => Ok(await enquiries.ListAsync(QueryValues, ct));

    [HttpPost("enquiries")]
    public async Task<IActionResult> CreateEnquiry([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct)
    {
        var (id, enquiryNo) = await enquiries.CreateAsync(request.OrEmpty(), ct);
        return StatusCode(201, new { id, enquiryNo });
    }

    [HttpPost("enquiries/{id:int}/transfer-registration")]
    public async Task<IActionResult> TransferRegistration(int id, CancellationToken ct) =>
        Ok(await enquiries.TransferToRegistrationAsync(id, ct));

    [HttpPost("enquiries/transfer-registration/bulk")]
    public async Task<IActionResult> TransferRegistrations(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EnquiryRegistrationTransferRequestDto? request,
        CancellationToken ct) =>
        Ok(await enquiries.TransferManyToRegistrationAsync(request?.Ids, ct));

    [HttpGet("enquiries/{id:int}")]
    public async Task<IActionResult> Enquiry(int id, CancellationToken ct) => Ok(await enquiries.GetAsync(id, ct));

    [HttpPut("enquiries/{id:int}")]
    public async Task<IActionResult> UpdateEnquiry(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct)
    {
        await enquiries.UpdateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpPost("enquiries/{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken ct)
    {
        await enquiries.RestoreAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ followUpOn?, visitOn?, note?, contacted?, followUpType?, followUpNote? }</summary>
    [HttpPut("{id:int}/follow-up")]
    public async Task<IActionResult> FollowUp(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EnquiryFollowUpRequestDto? request, CancellationToken ct)
    {
        await enquiries.PlanFollowUpAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    // ---- assessment and offers

    /// <summary>{ testDate, testMarks?, testMaxMarks? }</summary>
    [HttpPut("{id:int}/test")]
    public async Task<IActionResult> SetTest(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionTestRequestDto? request, CancellationToken ct)
    {
        await admissions.SetTestAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}/test")]
    public async Task<IActionResult> ClearTest(int id, CancellationToken ct)
    {
        await admissions.ClearTestAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ interviewDate, interviewTime, interviewPanel, interviewResult? }</summary>
    [HttpPut("{id:int}/interview")]
    public async Task<IActionResult> SetInterview(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionInterviewRequestDto? request, CancellationToken ct)
    {
        await admissions.SetInterviewAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}/interview")]
    public async Task<IActionResult> ClearInterview(int id, CancellationToken ct)
    {
        await admissions.ClearInterviewAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ offerExpiry }</summary>
    [HttpPut("{id:int}/offer")]
    public async Task<IActionResult> SetOffer(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionOfferRequestDto? request, CancellationToken ct)
    {
        await admissions.SetOfferExpiryAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    // ---- records

    /// <summary>?status=</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, CancellationToken ct) => Ok(await admissions.ListAsync(status, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await admissions.CreateAsync(request.OrEmpty(), ct) });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionFormRequestDto? request, CancellationToken ct)
    {
        await admissions.UpdateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ status: applied|approved|waitlisted|rejected|enquiry }</summary>
    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> Status(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionStatusRequestDto? request, CancellationToken ct)
    {
        await admissions.ChangeStatusAsync(id, request?.Status, ct);
        return Ok(new { ok = true });
    }

    /// <summary>{ admissionNo? } : creates the student and their login and bills the class fees.</summary>
    [HttpPost("{id:int}/enroll")]
    public async Task<IActionResult> Enroll(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AdmissionEnrollRequestDto? request, CancellationToken ct) =>
        Ok(await admissions.EnrollAsync(id, request.OrEmpty(), user.Name, ct));

    /// <summary>Soft delete (restorable from the Deleted tab); ?permanent=1 removes one that is already deleted.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] string? permanent, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(permanent)) await enquiries.PurgeAsync(id, ct);
        else await enquiries.SoftDeleteAsync(id, user.Name, ct);
        return Ok(new { ok = true });
    }
}
