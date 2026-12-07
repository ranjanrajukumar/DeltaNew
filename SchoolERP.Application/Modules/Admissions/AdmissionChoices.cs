using System.Text.Json;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;
using SchoolERP.Contracts.DTOs.Admissions;
using SchoolERP.Contracts.DTOs.Transport;
using SchoolERP.Contracts.DTOs.Hostel;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>
/// What a family asks for at registration besides the class: electives, activities, transport, a hostel bed and a fee group
/// (the Node app's admissionChoices.service.js and admissionServices.service.js). They are kept on the admission and become
/// real when the applicant is enrolled. The activity, transport and hostel steps are ports of activities.register,
/// transport.assignStudent and hostel.allocateStudent: transport and hostel now run through their own services.
/// </summary>
public sealed class AdmissionChoices(
    IEnrolmentRepository enrolment, IStudentRepository students, ISubjectMapService subjectMap, IFeeBilling billing,
    IFeesService fees, ITransportService transport, IHostelService hostel, IUnitOfWork unitOfWork) : IAdmissionChoices
{
    private static readonly string[] Accepting = ["planned", "open"];

    /// <summary>Number(v) for a choices value (JavaScript rules); null when not a number.</summary>
    private static double? Num(JsonNode? v) => Body.AsNumber(v);

    /// <summary>Positive whole ids from a list, each once.</summary>
    private static List<int> Ids(JsonNode? list) =>
        list is JsonArray a
            ? a.Select(Num).Where(n => n is { } d && d > 0 && d == Math.Floor(d) && d <= int.MaxValue).Select(n => (int)n!.Value).Distinct().ToList()
            : [];

    /// <summary>Number(v) || null as an id.</summary>
    private static int? IdOf(JsonNode? v) => Num(v) is { } d && d != 0 && d == Math.Floor(d) && Math.Abs(d) <= int.MaxValue ? (int)d : null;

    /// <summary>The family's choices in the shape they are stored in on the admission (choices JSON column).</summary>
    private static JsonObject Stored(AdmissionChoicesDto? d) => new()
    {
        ["electiveIds"] = new JsonArray([.. (d?.ElectiveIds ?? []).Select(i => (JsonNode?)i)]),
        ["activityIds"] = new JsonArray([.. (d?.ActivityIds ?? []).Select(i => (JsonNode?)i)]),
        ["transportRouteId"] = d?.TransportRouteId,
        ["transportStopId"] = d?.TransportStopId,
        ["needsHostel"] = d?.NeedsHostel == true,
        ["hostelRoomId"] = d?.HostelRoomId,
        ["feeGroupId"] = d?.FeeGroupId,
    };

    public Task<JsonObject> CleanAsync(AdmissionChoicesDto? input, int? classId, CancellationToken ct = default) => CleanStoredAsync(Stored(input), classId, ct);

    private async Task<JsonObject> CleanStoredAsync(JsonObject c, int? classId, CancellationToken ct)
    {
        var electiveIds = Ids(c["electiveIds"]);
        var activityIds = Ids(c["activityIds"]);
        var needsHostel = c["needsHostel"] is JsonValue nh && nh.GetValueKind() == JsonValueKind.True;
        int? routeOut = null, stopOut = null, roomOut = null, groupOut = null;

        if (electiveIds.Count > 0)
        {
            if (classId is null) throw HttpException.BadRequest("Choose the grade applied for before choosing electives");
            var rows = await enrolment.ClassSubjectsWithSubjectAsync(electiveIds, ct);
            if (rows.Count != electiveIds.Count) throw HttpException.BadRequest("One of the chosen electives does not exist");
            var seen = new Dictionary<string, string>();
            foreach (var r in rows)
            {
                var name = r.Subject?.Name;
                if (r.ClassId != classId) throw HttpException.BadRequest($"{name} is not taught in the grade applied for");
                if (!r.IsElective) throw HttpException.BadRequest($"{name} is a core subject: every student takes it");
                var group = r.ElectiveGroup ?? $"subject:{r.Id}";
                if (seen.TryGetValue(group, out var other))
                    throw HttpException.BadRequest($"Choose only one of {other} and {name}: they are in the same elective group");
                seen[group] = name ?? "";
            }
        }
        if (activityIds.Count > 0)
        {
            var rows = await enrolment.ActivitiesAsync(activityIds, ct);
            if (rows.Count != activityIds.Count) throw HttpException.BadRequest("One of the chosen activities does not exist");
            foreach (var a in rows)
            {
                if (!Accepting.Contains(a.Status)) throw HttpException.BadRequest($"\"{a.Title}\" is not taking registrations ({a.Status})");
                if (a.ClassId is { } only && classId is { } cid && only != cid) throw HttpException.BadRequest($"\"{a.Title}\" is only for another class");
            }
        }
        var routeId = IdOf(c["transportRouteId"]);
        var stopId = IdOf(c["transportStopId"]);
        if (routeId is not null || stopId is not null)
        {
            if (routeId is null || stopId is null) throw HttpException.BadRequest("Choose both the transport route and the stop");
            if (await enrolment.RouteAsync(routeId.Value, ct) is null) throw HttpException.BadRequest("That transport route does not exist");
            var stop = await enrolment.StopAsync(stopId.Value, ct);
            if (stop is null || stop.RouteId != routeId) throw HttpException.BadRequest("That stop is not on the chosen route");
            (routeOut, stopOut) = (routeId, stopId);
        }
        if (IdOf(c["hostelRoomId"]) is { } roomId)
        {
            var room = await enrolment.RoomWithHostelAsync(roomId, ct) ?? throw HttpException.BadRequest("That hostel room does not exist");
            roomOut = room.Id;
            needsHostel = true; // choosing a room means the family wants a bed
        }
        if (new Body(c).Truthy("feeGroupId"))
        {
            var groupId = IdOf(c["feeGroupId"]);
            if (groupId is null || await enrolment.FeeGroupAsync(groupId.Value, ct) is null) throw HttpException.BadRequest("That fee group does not exist");
            groupOut = groupId;
        }
        return new JsonObject
        {
            ["electiveIds"] = new JsonArray([.. electiveIds.Select(i => (JsonNode?)i)]),
            ["activityIds"] = new JsonArray([.. activityIds.Select(i => (JsonNode?)i)]),
            ["transportRouteId"] = routeOut,
            ["transportStopId"] = stopOut,
            ["needsHostel"] = needsHostel,
            ["hostelRoomId"] = roomOut,
            ["feeGroupId"] = groupOut,
        };
    }

    public static JsonNode? Parse(string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return null;
        try { return JsonNode.Parse(stored); }
        catch (JsonException) { return null; }
    }

    public async Task<List<string>> ApplyAsync(Admission admission, int studentId, CancellationToken ct = default)
    {
        var todo = new List<string>();
        if (Parse(admission.Choices) is not JsonObject c) return todo;

        async Task Attempt(string what, Func<Task> step)
        {
            try { await step(); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                unitOfWork.DiscardChanges();
                todo.Add($"{what}: {ex.Message}");
            }
        }

        var electives = Ids(c["electiveIds"]);
        if (electives.Count > 0) await Attempt("Electives", () => subjectMap.SetStudentElectivesAsync(studentId, electives, ct));
        foreach (var activityId in Ids(c["activityIds"]))
        {
            var title = (await enrolment.ActivitiesAsync([activityId], ct)).FirstOrDefault()?.Title;
            await Attempt($"Activity {title ?? activityId.ToString()}", () => RegisterForActivityAsync(activityId, studentId, ct));
        }
        if (IdOf(c["transportRouteId"]) is { } routeId)
            await Attempt("Transport", () => transport.AssignStudentAsync(
                new TransportAssignmentRequestDto(studentId, routeId, IdOf(c["transportStopId"]), Clock.Today(), null, null, null, null), ct));
        if (new Body(c).Truthy("feeGroupId") && IdOf(c["feeGroupId"]) is { } groupId)
            await Attempt("Fee group", async () =>
            {
                foreach (var item in await enrolment.FeeGroupItemsAsync(groupId, ct))
                    await billing.BillStudentsAsync([studentId], item.Title, item.Amount, item.DueDate, ct);
            });
        if (IdOf(c["hostelRoomId"]) is { } roomId)
            await Attempt("Hostel", () => hostel.AllocateStudentAsync(
                new HostelAllocationRequestDto(studentId, roomId, Clock.Today(), null, null, null, null, null, null, null, null), ct));
        else if (c["needsHostel"] is JsonValue nh && nh.GetValueKind() == JsonValueKind.True)
            todo.Add("Hostel: the family asked for a hostel bed. Allocate a room under Hostel â†’ Room allocation.");
        return todo;
    }

    // ---------------------------------------------------------------- the enrolment steps of other modules

    /// <summary>activities.register(id, { studentIds: [studentId] })</summary>
    private Task RegisterForActivityAsync(int activityId, int studentId, CancellationToken ct) => unitOfWork.InTransactionAsync(async () =>
    {
        var activity = await enrolment.LockActivityAsync(activityId, ct) ?? throw HttpException.NotFound("Activity not found");
        if (!Accepting.Contains(activity.Status)) throw HttpException.Conflict($"Registration is closed for a {activity.Status} activity");
        var student = await students.GetAsync(studentId, ct);
        if (student is null || student.Status != "active") throw HttpException.BadRequest("Every student must exist and be active");
        if (activity.ClassId is { } only && student.ClassId != only) throw HttpException.BadRequest("This activity is only for its own class");
        var existing = (await enrolment.ParticipantIdsAsync(activityId, ct)).ToHashSet();
        if (existing.Contains(studentId)) return true;
        if (activity.Capacity is { } cap and > 0 && existing.Count + 1 > cap)
            throw HttpException.Conflict($"Only {Math.Max(cap - existing.Count, 0)} place(s) left (capacity {cap})");
        enrolment.AddParticipant(new ActivityParticipant
        {
            ActivityId = activityId, StudentId = studentId, Consent = activity.RequiresConsent ? "pending" : "not_required",
        });
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }, ct);

    // ---------------------------------------------------------------- fee preview and services

    public Task<object> FeePreviewAsync(int? classId, AdmissionChoicesDto? choices, CancellationToken ct = default) =>
        FeePreviewOfStoredAsync(classId, Stored(choices), ct);

    /// <summary>The fee preview of choices as stored on an admission.</summary>
    private async Task<object> FeePreviewOfStoredAsync(int? classId, JsonObject c, CancellationToken ct)
    {
        var items = new List<(string Source, string Title, decimal Amount, DateOnly? DueDate, bool Monthly)>();
        if (classId is { } cid)
            foreach (var f in await enrolment.StructureAsync(cid, ct)) items.Add(("Class fees", f.Title, f.Amount, f.DueDate, false));
        if (new Body(c).Truthy("feeGroupId") && IdOf(c["feeGroupId"]) is { } groupId)
            foreach (var i in await enrolment.FeeGroupItemsAsync(groupId, ct)) items.Add(("Fee group", i.Title, i.Amount, i.DueDate, false));
        if (IdOf(c["transportRouteId"]) is { } routeId && await enrolment.RouteAsync(routeId, ct) is { } route && route.MonthlyFee > 0)
            items.Add(("Transport", $"{route.Name} (per month)", route.MonthlyFee, null, true));
        if (IdOf(c["hostelRoomId"]) is { } roomId && await enrolment.RoomWithHostelAsync(roomId, ct) is { } room && room.MonthlyFee > 0)
            items.Add(("Hostel", $"Room {room.RoomNo} (per month)", room.MonthlyFee, null, true));
        return new
        {
            items = items.Select(i => new { source = i.Source, title = i.Title, amount = i.Amount, dueDate = i.DueDate, monthly = i.Monthly }),
            oneTime = items.Where(i => !i.Monthly).Sum(i => i.Amount),
            monthly = items.Where(i => i.Monthly).Sum(i => i.Amount),
        };
    }

    public async Task<object> DescribeAsync(Admission admission, CancellationToken ct = default)
    {
        var c = Parse(admission.Choices) as JsonObject ?? new JsonObject();
        var electiveIds = Ids(c["electiveIds"]);
        var electives = electiveIds.Count > 0 ? (await enrolment.ClassSubjectsWithSubjectAsync(electiveIds, ct)).Select(r => r.Subject?.Name).ToList() : [];
        var activityIds = Ids(c["activityIds"]);
        var activities = activityIds.Count > 0 ? (await enrolment.ActivitiesAsync(activityIds, ct)).Select(a => a.Title).ToList() : [];

        object? transport = null;
        if (IdOf(c["transportRouteId"]) is { } routeId && await enrolment.RouteAsync(routeId, ct) is { } route)
        {
            var stop = IdOf(c["transportStopId"]) is { } stopId ? await enrolment.StopAsync(stopId, ct) : null;
            transport = new { route = route.Name, stop = stop?.Name, monthlyFee = route.MonthlyFee };
        }
        object? hostel = null;
        if (IdOf(c["hostelRoomId"]) is { } roomId)
            hostel = await enrolment.RoomWithHostelAsync(roomId, ct) is { } room
                ? new { hostel = room.Hostel?.Name, room = room.RoomNo, monthlyFee = room.MonthlyFee }
                : new { requested = true };
        else if (c["needsHostel"] is JsonValue nh && nh.GetValueKind() == JsonValueKind.True) hostel = new { requested = true };
        var group = new Body(c).Truthy("feeGroupId") && IdOf(c["feeGroupId"]) is { } gid ? await enrolment.FeeGroupAsync(gid, ct) : null;

        object? studentFees = null;
        if (admission.StudentId is { } studentId)
        {
            var list = await fees.ListAsync(studentId, null, null, ct);
            decimal Sum(string key) => list.Sum(f => f[key]?.GetValue<decimal>() ?? 0);
            studentFees = new
            {
                total = Sum("amount"),
                paid = Sum("paidAmount"),
                balance = Sum("balance"),
                items = list.Select(f => new
                {
                    id = f["id"]?.DeepClone(), title = f["title"]?.DeepClone(), amount = f["amount"]?.DeepClone(), paid = f["paidAmount"]?.DeepClone(),
                    balance = f["balance"]?.DeepClone(), dueDate = f["dueDate"]?.DeepClone(), status = f["status"]?.DeepClone(),
                }),
            };
        }
        return new
        {
            electives,
            activities,
            transport,
            hostel,
            feeGroup = group?.Name,
            feePreview = await FeePreviewOfStoredAsync(admission.ClassId, c, ct),
            studentFees,
        };
    }
}
