using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Documents;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Documents;

/// <inheritdoc cref="IIdCardDesignService"/>
public sealed partial class IdCardDesignService(ISettingRepository settings, ICurrentUser user, IUnitOfWork unitOfWork) : IIdCardDesignService
{
    private const string Key = "idcard.design";

    private static readonly (string Key, string Label)[] StudentFields =
        [("admissionNo", "Admission no"), ("rollNo", "Roll no"), ("className", "Class"), ("dob", "Date of birth"), ("guardianName", "Guardian"), ("guardianPhone", "Phone")];

    private static readonly (string Key, string Label)[] StaffFields =
        [("staffNo", "Staff no"), ("designation", "Designation"), ("departmentName", "Department"), ("phone", "Phone"), ("email", "Email"), ("joinDate", "Joined")];

    private static IdCardDesignDto Default() => new(
        "#1e293b", "#2563eb", true, true, "", "",
        new IdCardPartDto("Student ID", ["admissionNo", "className", "dob", "guardianName", "guardianPhone"]),
        new IdCardPartDto("Staff ID", ["staffNo", "designation", "departmentName", "phone"]));

    public JsonObject Fields
    {
        get
        {
            JsonObject Map((string Key, string Label)[] fields)
            {
                var o = new JsonObject();
                foreach (var (k, l) in fields) o[k] = l;
                return o;
            }
            return new JsonObject { ["student"] = Map(StudentFields), ["staff"] = Map(StaffFields) };
        }
    }

    private static string Text(string? v, string label, int max)
    {
        var t = (v ?? "").Trim();
        if (t.Length > max) throw HttpException.BadRequest($"{label} must be {max} characters or fewer");
        return t;
    }

    private static IdCardPartDto CleanPart(IdCardPartDto? input, IdCardPartDto fallback, string kind, (string Key, string Label)[] allowed)
    {
        var fields = input?.Fields ?? fallback.Fields!;
        var bad = fields.FirstOrDefault(f => allowed.All(a => a.Key != f));
        if (bad is not null) throw HttpException.BadRequest($"\"{bad}\" cannot be shown on a {kind} card");
        var title = Text(input?.Title ?? fallback.Title, $"{(kind == "student" ? "Student" : "Staff")} card title", 30);
        if (title == "") throw HttpException.BadRequest($"The {kind} card needs a title");
        // keep the fixed order, whatever order the browser sent
        return new IdCardPartDto(title, allowed.Select(a => a.Key).Where(fields.Contains).ToList());
    }

    /// <summary>Checks a design and returns a clean copy; anything missing falls back to the default.</summary>
    private static IdCardDesignDto Clean(IdCardDesignDto input)
    {
        var d = Default();
        var header = input.HeaderColor ?? d.HeaderColor!;
        var accent = input.AccentColor ?? d.AccentColor!;
        if (!Color().IsMatch(header)) throw HttpException.BadRequest("Header colour must look like #1e293b");
        if (!Color().IsMatch(accent)) throw HttpException.BadRequest("Accent colour must look like #1e293b");
        return new IdCardDesignDto(
            header.ToLowerInvariant(), accent.ToLowerInvariant(), input.ShowLogo ?? d.ShowLogo, input.ShowAcademicYear ?? d.ShowAcademicYear,
            Text(input.FooterText ?? d.FooterText, "Footer text", 60), Text(input.SignatureLabel ?? d.SignatureLabel, "Signature label", 40),
            CleanPart(input.Student, d.Student!, "student", StudentFields), CleanPart(input.Staff, d.Staff!, "staff", StaffFields));
    }

    public async Task<IdCardDesignDto> GetAsync(CancellationToken ct = default)
    {
        var row = await settings.GetByKeyAsync(Key, ct);
        if (row is null) return Default();
        try
        {
            return Clean(JsonSerializer.Deserialize<IdCardDesignDto>(row.Value, JsonDefaults.Options) ?? Default());
        }
        catch (Exception e) when (e is JsonException or HttpException)
        {
            return Default();
        }
    }

    public async Task<IdCardDesignDto> SaveAsync(IdCardDesignDto input, CancellationToken ct = default)
    {
        var design = Clean(input);
        var json = JsonSerializer.Serialize(design, JsonDefaults.Options);
        var row = await settings.FindByKeyAsync(Key, ct);
        if (row is null) settings.Add(new Setting { Key = Key, Value = json, UpdatedByName = user.Name, UpdatedAt = DateTime.UtcNow });
        else
        {
            row.Value = json;
            row.UpdatedByName = user.Name;
            row.UpdatedAt = DateTime.UtcNow;
        }
        await unitOfWork.SaveChangesAsync(ct);
        return design;
    }

    public async Task<IdCardDesignDto> ResetAsync(CancellationToken ct = default)
    {
        if (await settings.FindByKeyAsync(Key, ct) is { } row)
        {
            settings.Remove(row);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return Default();
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex Color();
}
