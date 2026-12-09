using System.Globalization;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Messaging;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Messaging;

/// <summary>History, broadcasts, templates and fee reminders (the Node app's messaging.routes.js and messaging.service.js).</summary>
public sealed class MessageCenterService(
    IMessageCenterRepository repository, IMessagingService messaging, IMessageDelivery delivery, IFeesService fees,
    ISettingsReader settings, ICurrentUser user, IUnitOfWork unitOfWork) : IMessageCenterService
{
    private const int MaxRecipients = 500;
    private const int HistoryLimit = 300;

    private sealed record Recipient(string To, string? Name, int? StudentId, Dictionary<string, string?> Vars);

    private sealed record DeliveryStatus(string Status);

    public async Task<JsonObject> StatusAsync(CancellationToken ct = default)
    {
        var (email, sms) = delivery.ProviderStatus();
        return new JsonObject
        {
            ["email"] = email,
            ["sms"] = sms,
            ["defaults"] = new JsonObject
            {
                ["absence"] = await settings.GetStringAsync("notify.absenceTemplate", ct),
                ["feeReminder"] = await settings.GetStringAsync("notify.feeReminderTemplate", ct),
            },
        };
    }

    public async Task<List<JsonObject>> HistoryAsync(string? channel, string? status, string? kind, CancellationToken ct = default) =>
        (await repository.HistoryAsync(channel, status, kind, HistoryLimit, ct)).Select(MessagingService.Shape).ToList();

    public async Task<JsonObject> SendAsync(MessageSendRequestDto request, CancellationToken ct = default) =>
        MessagingService.Shape(await messaging.SendMessageAsync(request.Channel, request.To, request.ToName, request.Subject, request.Body,
            sentByName: user.Name, ct: ct));

    // ---------------------------------------------------------------- audiences

    /// <summary>
    /// Who a broadcast reaches. SMS goes to each active student's guardian phone; email goes once to each parent portal account
    /// (with the matching children). People without the needed contact are counted as skipped.
    /// </summary>
    private async Task<(List<Recipient> Recipients, int Skipped)> ResolveAudienceAsync(MessageBroadcastRequestDto r, CancellationToken ct)
    {
        if (r.Channel is not ("email" or "sms")) throw HttpException.BadRequest("Channel must be email or sms");
        if (r.Audience == "staff") return await StaffAudienceAsync(r.Channel, ct);
        if (r.Audience == "group") return await GroupAudienceAsync(r.Channel, r.GroupId, ct);
        var classId = r.ClassId is { } c && c != 0 ? c : (int?)null;
        var school = await settings.GetStringAsync("school.name", ct);

        if (r.Channel == "sms")
        {
            var recipients = new List<Recipient>();
            var skipped = 0;
            foreach (var s in await repository.ActiveStudentsAsync(classId, ct))
            {
                var to = delivery.NormalizePhone(s.GuardianPhone);
                if (to is null)
                {
                    skipped++;
                    continue;
                }
                recipients.Add(new Recipient(to, s.GuardianName, s.Id, new()
                {
                    ["school"] = school,
                    ["guardian"] = string.IsNullOrEmpty(s.GuardianName) ? "Parent" : s.GuardianName,
                    ["student"] = $"{s.FirstName} {s.LastName}",
                    ["class"] = MessagingService.ClassName(s.SchoolClass),
                }));
            }
            return (recipients, skipped);
        }

        var parents = await repository.ParentsOfActiveStudentsAsync(classId, ct);
        return (parents.Select(p => new Recipient(p.User?.Email ?? "", p.Name, null, new()
        {
            ["school"] = school,
            ["guardian"] = p.Name,
            ["student"] = string.Join(", ", p.ParentStudents.Select(l => $"{l.Student!.FirstName} {l.Student.LastName}")),
            ["class"] = string.Join(", ", p.ParentStudents.Select(l => MessagingService.ClassName(l.Student!.SchoolClass)).Distinct()),
        })).ToList(), 0);
    }

    /// <summary>Active staff, reached by their own email address or phone; staff without it are counted as skipped.</summary>
    private async Task<(List<Recipient>, int)> StaffAudienceAsync(string channel, CancellationToken ct)
    {
        var school = await settings.GetStringAsync("school.name", ct);
        var recipients = new List<Recipient>();
        var skipped = 0;
        foreach (var s in await repository.ActiveStaffAsync(ct))
        {
            var email = (s.Email ?? "").Trim();
            var to = channel == "sms" ? delivery.NormalizePhone(s.Phone) : MessagingService.IsEmail(email) ? email : null;
            if (to is null)
            {
                skipped++;
                continue;
            }
            var name = $"{s.FirstName} {s.LastName}";
            recipients.Add(new Recipient(to, name, null, new() { ["school"] = school, ["guardian"] = name, ["student"] = "", ["class"] = "" }));
        }
        return (recipients, skipped);
    }

    /// <summary>A user group's members by their login email. Logins have no phone number, so groups are email only.</summary>
    private async Task<(List<Recipient>, int)> GroupAudienceAsync(string channel, int? groupId, CancellationToken ct)
    {
        if (channel != "email") throw HttpException.BadRequest("User groups can only be emailed: logins have no phone number");
        if (groupId is not { } id || id == 0) throw HttpException.BadRequest("Choose a group");
        var school = await settings.GetStringAsync("school.name", ct);
        return ((await repository.GroupMembersAsync(id, ct)).Select(m => new Recipient(m.User!.Email, m.User.Name, null,
            new() { ["school"] = school, ["guardian"] = m.User.Name, ["student"] = "", ["class"] = "" })).ToList(), 0);
    }

    public async Task<JsonObject> AudienceAsync(MessageBroadcastRequestDto request, CancellationToken ct = default)
    {
        var (recipients, skipped) = await ResolveAudienceAsync(request, ct);
        return new JsonObject { ["reachable"] = recipients.Count, ["skipped"] = skipped };
    }

    /// <summary>One send; bad input for a single recipient is recorded as failed instead of stopping the run.</summary>
    private async Task<DeliveryStatus> TrySendAsync(string channel, string to, string? toName, string? subject, string body, string kind, int? studentId, CancellationToken ct)
    {
        try
        {
            var m = await messaging.SendMessageAsync(channel, to, toName, subject, body, kind, studentId, user.Name, ct);
            return new DeliveryStatus(m.Status);
        }
        catch (HttpException)
        {
            unitOfWork.DiscardChanges();
            return new DeliveryStatus("failed");
        }
    }

    private static JsonObject Tally(List<DeliveryStatus> results, int skipped) => new()
    {
        ["total"] = results.Count + skipped,
        ["sent"] = results.Count(r => r.Status == "sent"),
        ["logged"] = results.Count(r => r.Status == "logged"),
        ["failed"] = results.Count(r => r.Status == "failed"),
        ["skipped"] = skipped,
    };

    public async Task<JsonObject> BroadcastAsync(MessageBroadcastRequestDto request, CancellationToken ct = default)
    {
        var (recipients, skipped) = await ResolveAudienceAsync(request, ct);
        if (recipients.Count == 0) throw HttpException.BadRequest("Nobody in this audience has a usable contact");
        if (recipients.Count > MaxRecipients)
            throw HttpException.BadRequest($"Too many recipients ({recipients.Count}); limit is {MaxRecipients}. Choose a class.");
        var results = new List<DeliveryStatus>();
        foreach (var r in recipients)
            results.Add(await TrySendAsync(request.Channel!, r.To, r.Name, MessagingService.Render(request.Subject, r.Vars),
                MessagingService.Render(request.Body, r.Vars), "broadcast", r.StudentId, ct));
        return Tally(results, skipped);
    }

    // ---------------------------------------------------------------- templates

    public Task<List<MessageTemplate>> TemplatesAsync(CancellationToken ct = default) => repository.ListOrderedByAsync(t => t.Name, ct);

    public async Task<int> SaveTemplateAsync(int? id, MessageTemplateRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Body)) throw HttpException.BadRequest("Name and text are required");
        if (request.Channel is not ("email" or "sms")) throw HttpException.BadRequest("Channel must be email or sms");
        var template = id is { } existing
            ? await repository.FindAsync(existing, ct) ?? throw HttpException.NotFound("Template not found")
            : new MessageTemplate();
        template.Name = request.Name.Trim();
        template.Channel = request.Channel;
        template.Subject = request.Channel == "email" && !string.IsNullOrEmpty(request.Subject) ? request.Subject : null;
        template.Body = request.Body;
        if (id is null) repository.Add(template);
        await unitOfWork.SaveChangesAsync(ct);
        return template.Id;
    }

    public async Task DeleteTemplateAsync(int id, CancellationToken ct = default)
    {
        var template = await repository.FindAsync(id, ct) ?? throw HttpException.NotFound("Template not found");
        repository.Remove(template);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- fee reminders

    private static long ToCents(JsonNode? value) => (long)Math.Floor((Common.Helpers.Body.AsNumber(value) ?? 0) * 100 + 0.5);

    private static string Money(long cents) => (cents / 100.0).ToString("0.00", CultureInfo.InvariantCulture);

    public async Task<List<JsonObject>> PreviewFeeRemindersAsync(int? classId, CancellationToken ct = default)
    {
        var overdue = await fees.ListAsync(null, classId is { } c && c != 0 ? c : null, "overdue", ct);
        var grouped = new Dictionary<int, (long Cents, List<string> Titles)>();
        foreach (var f in overdue)
        {
            var studentId = (int)f["studentId"]!;
            var entry = grouped.GetValueOrDefault(studentId, (0, new List<string>()));
            entry.Cents += ToCents(f["balance"]);
            entry.Titles.Add((string?)f["title"] ?? "");
            grouped[studentId] = entry;
        }
        var students = await repository.StudentsWithClassAsync(grouped.Keys.ToList(), ct);
        var hours = await settings.GetNumberAsync("notify.reminderCooldownHours", ct);
        var since = DateTime.UtcNow.AddHours(-hours);
        var reminded = (await repository.RemindedSinceAsync(students.Select(s => s.Id).ToList(), since, ct)).ToHashSet();
        return students.Select(s => new JsonObject
        {
            ["studentId"] = s.Id,
            ["name"] = $"{s.FirstName} {s.LastName}",
            ["className"] = MessagingService.ClassName(s.SchoolClass),
            ["guardianName"] = s.GuardianName,
            ["guardianPhone"] = s.GuardianPhone,
            ["hasPhone"] = delivery.NormalizePhone(s.GuardianPhone) is not null,
            ["overdue"] = Money(grouped[s.Id].Cents),
            ["items"] = string.Join(", ", grouped[s.Id].Titles),
            ["remindedToday"] = reminded.Contains(s.Id),
        }).ToList();
    }

    public async Task<JsonObject> SendFeeRemindersAsync(FeeReminderRequestDto request, CancellationToken ct = default)
    {
        var preview = await PreviewFeeRemindersAsync(request.ClassId, ct);
        var targets = preview.Where(r => (bool)r["hasPhone"]! && !(bool)r["remindedToday"]!).ToList();
        if (targets.Count > MaxRecipients)
            throw HttpException.BadRequest($"Too many recipients ({targets.Count}); limit is {MaxRecipients}. Choose a class.");
        var school = await settings.GetStringAsync("school.name", ct);
        var template = string.IsNullOrEmpty(request.Body) ? await settings.GetStringAsync("notify.feeReminderTemplate", ct) : request.Body;
        var results = new List<DeliveryStatus>();
        foreach (var r in targets)
        {
            var guardianName = (string?)r["guardianName"];
            var text = MessagingService.Render(template, new Dictionary<string, string?>
            {
                ["school"] = school,
                ["guardian"] = string.IsNullOrEmpty(guardianName) ? "Parent" : guardianName,
                ["student"] = (string?)r["name"],
                ["class"] = (string?)r["className"],
                ["amount"] = (string?)r["overdue"],
                ["items"] = (string?)r["items"],
            });
            results.Add(await TrySendAsync("sms", (string?)r["guardianPhone"] ?? "", guardianName, null, text, "fee_reminder", (int)r["studentId"]!, ct));
        }
        var tally = Tally(results, preview.Count - targets.Count);
        tally["alreadyReminded"] = preview.Count(r => (bool)r["hasPhone"]! && (bool)r["remindedToday"]!);
        return tally;
    }
}
