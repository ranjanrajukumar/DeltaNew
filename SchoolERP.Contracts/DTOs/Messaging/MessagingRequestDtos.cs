namespace SchoolERP.Contracts.DTOs.Messaging;

/// <summary>POST /api/messaging/send { channel, to, toName?, subject?, body }.</summary>
public sealed record MessageSendRequestDto(string? Channel, string? To, string? ToName, string? Subject, string? Body);

/// <summary>POST /api/messaging/broadcast { channel, classId?, audience?, groupId?, subject?, body } (also the audience query).</summary>
public sealed record MessageBroadcastRequestDto(string? Channel, int? ClassId, string? Audience, int? GroupId, string? Subject, string? Body);

/// <summary>POST and PUT /api/messaging/templates { name, channel, subject?, body }.</summary>
public sealed record MessageTemplateRequestDto(string? Name, string? Channel, string? Subject, string? Body);

/// <summary>POST /api/messaging/fee-reminders { classId?, body? }.</summary>
public sealed record FeeReminderRequestDto(int? ClassId, string? Body);
