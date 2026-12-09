using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Admissions;

/// <summary>
/// Unique enquiry numbers. The school's formula (setting numbering.enquiry) is used when one is set; left blank, numbers are
/// made automatically as ENQ-{YYYY}-{SEQ:4}. A number is never reused, deleted enquiries included.
/// </summary>
public static class EnquiryNumbers
{
    /// <summary>The automatic formula, used when the school has not set one. Matches the numbers shown before they were stored.</summary>
    public const string AutoFormula = "ENQ-{YYYY}-{SEQ:4}";

    public static async Task<string> NextAsync(ISettingsReader settings, IAdmissionRepository admissions, CancellationToken ct)
    {
        var formula = (await settings.GetStringAsync("numbering.enquiry", ct)).Trim();
        return await Numbering.NextAsync(
            formula == "" ? AutoFormula : formula,
            async () => await admissions.MaxIdAsync(ct),
            async candidate => await admissions.EnquiryNoExistsAsync(candidate, ct));
    }

    /// <summary>Gives a new record its number unless it already has one.</summary>
    public static async Task AssignAsync(Admission a, ISettingsReader settings, IAdmissionRepository admissions, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(a.EnquiryNo)) a.EnquiryNo = await NextAsync(settings, admissions, ct);
    }

    /// <summary>The number to show: the stored one, or for an old record saved before numbers were stored, the one it was shown with.</summary>
    public static string Display(Admission a) => a.EnquiryNo ?? $"ENQ-{a.CreatedAt.ToLocalTime().Year}-{a.Id:D4}";
}
