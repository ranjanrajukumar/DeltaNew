using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Settings;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Settings;

/// <summary>
/// The master lists the forms choose from (the Node app's settings/masters.js). Each list is a row of master_types; a built-in
/// list keeps its options in a table of its own (MasterTables), a list the school added in master_items. The built-in lists below
/// are created on first start with their starting options; a school
/// can rename them, and add lists of its own.
/// </summary>
public sealed partial class MastersService(IMasterTypeRepository types, IMasterItemRepository items, IUnitOfWork unitOfWork) : IMastersService
{
    /// <summary>A built-in list: its label, whether it is a document list (items can be required), and its starting options.</summary>
    public sealed record BuiltInType(string Label, bool Documents, IReadOnlyList<(string Name, bool Required)> Defaults);

    private static BuiltInType List(string label, params string[] names) => new(label, false, names.Select(n => (n, false)).ToList());

    private static BuiltInType Docs(string label, params (string, bool)[] names) => new(label, true, names);

    /// <summary>The built-in lists by key, in display order. The forms and the admission rules use these keys.</summary>
    public static readonly IReadOnlyList<(string Key, BuiltInType Type)> BuiltIn =
    [
        ("religion", List("Religion", "Hindu", "Muslim", "Christian", "Sikh", "Buddhist", "Jain", "Parsi", "Other")),
        ("category", List("Category", "General", "OBC", "SC", "ST", "EWS", "Other")),
        ("nationality", List("Nationality", "Indian", "Other")),
        ("mother_tongue", List("Mother tongue",
            "Hindi", "English", "Marathi", "Gujarati", "Bengali", "Tamil", "Telugu", "Kannada", "Malayalam", "Punjabi", "Urdu", "Odia",
            "Assamese", "Other")),
        ("state", List("State / UT",
            "Andhra Pradesh", "Arunachal Pradesh", "Assam", "Bihar", "Chhattisgarh", "Goa", "Gujarat", "Haryana", "Himachal Pradesh",
            "Jharkhand", "Karnataka", "Kerala", "Madhya Pradesh", "Maharashtra", "Manipur", "Meghalaya", "Mizoram", "Nagaland", "Odisha",
            "Punjab", "Rajasthan", "Sikkim", "Tamil Nadu", "Telangana", "Tripura", "Uttar Pradesh", "Uttarakhand", "West Bengal",
            "Andaman and Nicobar Islands", "Chandigarh", "Dadra and Nagar Haveli and Daman and Diu", "Delhi", "Jammu and Kashmir",
            "Ladakh", "Lakshadweep", "Puducherry")),
        ("relation", List("Relation",
            "Father", "Mother", "Grandfather", "Grandmother", "Uncle", "Aunt", "Brother", "Sister", "Legal guardian", "Other")),
        ("occupation", List("Occupation",
            "Business", "Government service", "Private service", "Professional", "Farmer", "Teacher", "Homemaker", "Retired",
            "Self-employed", "Other")),
        ("qualification", List("Qualification",
            "Below 10th", "10th", "12th", "Diploma", "Graduate", "Postgraduate", "B.Ed", "M.Ed", "Doctorate", "Other")),
        // What each process needs uploaded. A required document must be uploaded before an application can be submitted.
        ("application_document", Docs("Application documents",
            ("Birth certificate", true), ("Previous report card", false), ("Transfer certificate", false), ("Address proof", true),
            ("Passport-size photo", false))),
        ("student_document", Docs("Student documents",
            ("Birth certificate", true), ("Transfer certificate", false), ("Aadhaar / ID proof", false), ("Address proof", true),
            ("Vaccination record", false))),
        ("staff_document", Docs("Staff documents",
            ("ID proof", true), ("Qualification certificate", true), ("Experience letter", false), ("Address proof", false),
            ("Appointment letter", false))),
        ("marital_status", List("Marital status", "Single", "Married", "Divorced", "Widowed", "Other")),
        // the grades the admission forms offer under "Grade applying for", in this order (each matches classes of the same name)
        ("grade", List("Grade",
            "Nursery", "LKG", "UKG", "Grade 1", "Grade 2", "Grade 3", "Grade 4", "Grade 5", "Grade 6", "Grade 7", "Grade 8", "Grade 9",
            "Grade 10", "Grade 11", "Grade 12")),
    ];

    private static string CleanText(string? value, string what)
    {
        var text = (value ?? "").Trim();
        if (text == "") throw HttpException.BadRequest($"A {what} is required");
        if (text.Length > 100) throw HttpException.BadRequest($"The {what} must be 100 characters or fewer");
        return text;
    }

    private static int Position(double order) => double.IsFinite(order) ? (int)order : 0;

    // ---------------------------------------------------------------- lists and options

    public async Task<JsonObject> ListAsync(string? type, CancellationToken ct = default)
    {
        var lists = await types.ListAsync(ct);
        var only = string.IsNullOrEmpty(type) ? null : lists.FirstOrDefault(t => t.Key == type);
        var rows = string.IsNullOrEmpty(type) ? await items.ListAsync(null, ct)
            : only is null ? [] : await items.ListAsync(only.Id, ct);

        var keyOf = lists.ToDictionary(t => t.Id, t => t.Key);
        var grouped = new JsonObject();
        foreach (var t in lists) grouped[t.Key] = new JsonArray();
        foreach (var r in rows)
        {
            if (!keyOf.TryGetValue(r.TypeId, out var key) || grouped[key] is not JsonArray list) continue;
            list.Add(new JsonObject
            {
                ["id"] = r.Id, ["name"] = r.Name, ["active"] = r.Active, ["required"] = r.Required, ["sortOrder"] = r.SortOrder,
            });
        }
        var typeList = new JsonArray();
        foreach (var t in lists)
            typeList.Add(new JsonObject
            {
                ["id"] = t.Id, ["key"] = t.Key, ["label"] = t.Label, ["documents"] = t.Documents, ["system"] = t.IsSystem,
                ["sortOrder"] = t.SortOrder,
            });
        return new JsonObject { ["types"] = typeList, ["items"] = grouped };
    }

    public async Task<int> CreateAsync(MasterItemRequestDto request, CancellationToken ct = default)
    {
        var list = (string.IsNullOrEmpty(request.Type) ? null : await types.FindByKeyAsync(request.Type, ct))
            ?? throw HttpException.BadRequest("Unknown list");
        var name = CleanText(request.Name, "name");
        if (await items.NameTakenAsync(list.Id, name, ct)) throw HttpException.Conflict($"\"{name}\" is already in this list");
        // saved in the list's own table (master_religions, ...), or in master_items for a list the school added
        var item = MasterTables.NewItem(list.Key);
        item.TypeId = list.Id;
        item.Name = name;
        item.Required = list.Documents && request.Required == true;
        item.SortOrder = await items.MaxSortOrderAsync(list.Id, ct) + 1;
        items.Add(item);
        await unitOfWork.SaveChangesAsync(ct);
        return item.Id;
    }

    public async Task UpdateAsync(int id, MasterItemRequestDto request, CancellationToken ct = default)
    {
        var item = await items.FindAsync(id, ct) ?? throw HttpException.NotFound("Option not found");
        if (request.Name is not null)
        {
            var name = CleanText(request.Name, "name");
            if (name != item.Name && await items.NameTakenAsync(item.TypeId, name, ct))
                throw HttpException.Conflict($"\"{name}\" is already in this list");
            item.Name = name;
        }
        if (request.Active is { } active) item.Active = active;
        if (request.Required is { } required)
        {
            var list = await types.FindAsync(item.TypeId, ct);
            if (list is not { Documents: true }) throw HttpException.BadRequest("Only document lists have required items");
            item.Required = required;
        }
        if (request.SortOrder is { } order) item.SortOrder = Position(order);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var item = await items.FindAsync(id, ct) ?? throw HttpException.NotFound("Option not found");
        items.Remove(item);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- the lists themselves

    /// <summary>A key made from the label: "Blood group" becomes blood_group (blood_group_2 if taken).</summary>
    private async Task<string> NewKeyAsync(string label, CancellationToken ct)
    {
        var slug = NotKeyChars().Replace(label.ToLowerInvariant(), "_").Trim('_');
        if (slug == "" || char.IsDigit(slug[0])) slug = $"list_{slug}".TrimEnd('_');
        if (slug.Length > 26) slug = slug[..26].TrimEnd('_');
        var key = slug;
        for (var n = 2; await types.KeyTakenAsync(key, ct); n++) key = $"{slug}_{n}";
        return key;
    }

    public async Task<(int Id, string Key)> CreateTypeAsync(MasterTypeRequestDto request, CancellationToken ct = default)
    {
        var label = CleanText(request.Label, "list name");
        if (await types.LabelTakenAsync(label, null, ct)) throw HttpException.Conflict($"A list called \"{label}\" already exists");
        var list = new MasterType
        {
            Key = await NewKeyAsync(label, ct),
            Label = label,
            Documents = request.Documents == true,
            IsSystem = false,
            SortOrder = request.SortOrder is { } order ? Position(order) : await types.MaxSortOrderAsync(ct) + 1,
        };
        types.Add(list);
        await unitOfWork.SaveChangesAsync(ct);
        return (list.Id, list.Key);
    }

    public async Task UpdateTypeAsync(int id, MasterTypeRequestDto request, CancellationToken ct = default)
    {
        var list = await types.FindAsync(id, ct) ?? throw HttpException.NotFound("List not found");
        if (request.Label is not null)
        {
            var label = CleanText(request.Label, "list name");
            if (await types.LabelTakenAsync(label, id, ct)) throw HttpException.Conflict($"A list called \"{label}\" already exists");
            list.Label = label;
        }
        if (request.Documents is { } documents && documents != list.Documents)
            throw HttpException.BadRequest("Whether a list holds documents is set when it is created");
        if (request.SortOrder is { } order) list.SortOrder = Position(order);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteTypeAsync(int id, CancellationToken ct = default)
    {
        var list = await types.FindAsync(id, ct) ?? throw HttpException.NotFound("List not found");
        if (list.IsSystem) throw HttpException.Conflict($"\"{list.Label}\" is built in and used by the forms, so it cannot be deleted");
        types.Remove(list); // its options go with it
        await unitOfWork.SaveChangesAsync(ct);
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotKeyChars();
}
