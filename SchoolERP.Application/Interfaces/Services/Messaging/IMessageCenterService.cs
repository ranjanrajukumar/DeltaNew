using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Messaging;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// /api/messaging (the Node app's messaging.routes.js and messaging.service.js): provider status, history, one-off sends,
/// broadcasts, templates and fee reminders. Each message goes through <see cref="IMessagingService"/>.
/// </summary>
public interface IMessageCenterService
{
    /// <summary>{ email, sms, defaults: { absence, feeReminder } }: which providers are live (never secrets).</summary>
    Task<JsonObject> StatusAsync(CancellationToken ct = default);

    Task<List<JsonObject>> HistoryAsync(string? channel, string? status, string? kind, CancellationToken ct = default);

    Task<JsonObject> SendAsync(MessageSendRequestDto request, CancellationToken ct = default);

    /// <summary>{ reachable, skipped }: how many people a broadcast would reach.</summary>
    Task<JsonObject> AudienceAsync(MessageBroadcastRequestDto request, CancellationToken ct = default);

    /// <summary>Sends one message to everyone in the audience, personalised per recipient: { total, sent, logged, failed, skipped }.</summary>
    Task<JsonObject> BroadcastAsync(MessageBroadcastRequestDto request, CancellationToken ct = default);

    Task<List<MessageTemplate>> TemplatesAsync(CancellationToken ct = default);

    Task<int> SaveTemplateAsync(int? id, MessageTemplateRequestDto request, CancellationToken ct = default);

    Task DeleteTemplateAsync(int id, CancellationToken ct = default);

    /// <summary>What a fee-reminder run would do, without sending anything.</summary>
    Task<List<JsonObject>> PreviewFeeRemindersAsync(int? classId, CancellationToken ct = default);

    /// <summary>Texts every guardian with overdue fees not already reminded within the cooldown.</summary>
    Task<JsonObject> SendFeeRemindersAsync(FeeReminderRequestDto request, CancellationToken ct = default);
}
