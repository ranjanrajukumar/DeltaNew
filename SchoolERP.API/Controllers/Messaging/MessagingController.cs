using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Messaging;

namespace SchoolERP.API.Controllers;

/// <summary>/api/messaging: email and SMS to families and staff (messaging.routes.js; roles per endpoint).</summary>
[ApiController]
[Route("api/messaging")]
public sealed class MessagingController(IMessageCenterService center) : ControllerBase
{
    /// <summary>Which providers are live (never secrets), so the UI can say whether messages are really delivered.</summary>
    [HttpGet("status")]
    [RequireRole("admin", "accountant", "teacher")]
    public async Task<IActionResult> Status(CancellationToken ct) => Ok(await center.StatusAsync(ct));

    /// <summary>?channel=&amp;status=&amp;kind=</summary>
    [HttpGet("history")]
    [RequireRole("admin")]
    public async Task<IActionResult> History([FromQuery] string? channel, [FromQuery] string? status, [FromQuery] string? kind, CancellationToken ct) =>
        Ok(await center.HistoryAsync(channel, status, kind, ct));

    /// <summary>{ channel, to, toName?, subject?, body }</summary>
    [HttpPost("send")]
    [RequireRole("admin")]
    public async Task<IActionResult> Send([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MessageSendRequestDto? request, CancellationToken ct) =>
        StatusCode(201, await center.SendAsync(request.OrEmpty(), ct));

    /// <summary>?channel=&amp;classId=&amp;audience=&amp;groupId= : how many people a broadcast would reach.</summary>
    [HttpGet("audience")]
    [RequireRole("admin")]
    public async Task<IActionResult> Audience([FromQuery] string? channel, [FromQuery] string? classId, [FromQuery] string? audience, [FromQuery] string? groupId,
        CancellationToken ct) =>
        Ok(await center.AudienceAsync(new MessageBroadcastRequestDto(channel, QueryId(classId), audience, QueryId(groupId), null, null), ct));

    /// <summary>{ channel, classId?, audience?, groupId?, subject?, body } with {{guardian}} {{student}} {{class}} {{school}}</summary>
    [HttpPost("broadcast")]
    [RequireRole("admin")]
    public async Task<IActionResult> Broadcast([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MessageBroadcastRequestDto? request, CancellationToken ct) =>
        Ok(await center.BroadcastAsync(request.OrEmpty(), ct));

    [HttpGet("templates")]
    [RequireRole("admin")]
    public async Task<IActionResult> Templates(CancellationToken ct) => Ok(await center.TemplatesAsync(ct));

    /// <summary>{ name, channel, subject?, body }</summary>
    [HttpPost("templates")]
    [RequireRole("admin")]
    public async Task<IActionResult> CreateTemplate([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MessageTemplateRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await center.SaveTemplateAsync(null, request.OrEmpty(), ct) });

    [HttpPut("templates/{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> UpdateTemplate(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MessageTemplateRequestDto? request, CancellationToken ct)
    {
        await center.SaveTemplateAsync(id, request.OrEmpty(), ct);
        return Ok(new { ok = true });
    }

    [HttpDelete("templates/{id:int}")]
    [RequireRole("admin")]
    public async Task<IActionResult> DeleteTemplate(int id, CancellationToken ct)
    {
        await center.DeleteTemplateAsync(id, ct);
        return Ok(new { ok = true });
    }

    /// <summary>?classId= : what a fee-reminder run would do, without sending anything.</summary>
    [HttpGet("fee-reminders")]
    [RequireRole("admin", "accountant")]
    public async Task<IActionResult> PreviewFeeReminders([FromQuery] string? classId, CancellationToken ct) =>
        Ok(await center.PreviewFeeRemindersAsync(QueryId(classId), ct));

    /// <summary>{ classId?, body? }</summary>
    [HttpPost("fee-reminders")]
    [RequireRole("admin", "accountant")]
    public async Task<IActionResult> SendFeeReminders([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeReminderRequestDto? request, CancellationToken ct) =>
        Ok(await center.SendFeeRemindersAsync(request.OrEmpty(), ct));

    /// <summary>A query id; blank or not a number means none.</summary>
    private static int? QueryId(string? value) => int.TryParse(value?.Trim(), out var n) && n != 0 ? n : null;
}
