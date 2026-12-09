using System.Text.Json.Nodes;
using SchoolERP.Application.Modules.Files;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// The settings page, the school profile and logo, and the school's public face (the Node app's settings.routes.js and
/// publicSchool.routes.js). The values themselves are read and validated by <see cref="ISettingsReader"/>.
/// </summary>
public interface ISettingsAdminService
{
    /// <summary>{ school, attendanceMinPercent, paymentMethods, allowPartialPayments }: the few values every staff screen needs.</summary>
    Task<JsonObject> PublicSettingsAsync(CancellationToken ct = default);

    /// <summary>{ fields, years, lastUpdated, logo }</summary>
    Task<JsonObject> ProfileAsync(CancellationToken ct = default);

    /// <summary>Saves school profile values; any key outside the profile group is refused.</summary>
    Task SaveProfileAsync(JsonObject? values, CancellationToken ct = default);

    Task<List<object>> DescribeAllAsync(CancellationToken ct = default);

    Task SaveAsync(JsonObject? values, CancellationToken ct = default);

    Task ResetAsync(string key, CancellationToken ct = default);

    /// <summary>The logo's bytes and type; 404 when none was uploaded.</summary>
    Task<FilesService.Download> LogoAsync(CancellationToken ct = default);

    /// <summary>Replaces the logo (PNG or JPEG, judged from its bytes); returns { name, size }.</summary>
    Task<JsonObject> SaveLogoAsync(byte[] bytes, string? name, CancellationToken ct = default);

    Task DeleteLogoAsync(CancellationToken ct = default);

    /// <summary>{ name, motto, address, phone, email, website, logoVersion }: readable without signing in.</summary>
    Task<JsonObject> PublicSchoolAsync(CancellationToken ct = default);
}
