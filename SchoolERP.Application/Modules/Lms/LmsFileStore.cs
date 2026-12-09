using System.Security.Cryptography;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;

namespace SchoolERP.Application.Modules.Lms;

/// <summary>
/// LMS file bytes (the Node app's lmsFiles.service.js): kept outside the database in the upload folder's lms/ sub-folder under an
/// opaque 64-hex key (lms/&lt;key&gt;.blob). Only the key and the file's metadata are stored in the LMS rows.
/// </summary>
public sealed partial class LmsFileStore(IFileStorage storage)
{
    [GeneratedRegex("^[a-f0-9]{64}$")]
    private static partial Regex SafeKey();

    private static string ObjectName(string? key) =>
        key is not null && SafeKey().IsMatch(key) ? $"lms/{key}.blob" : throw HttpException.NotFound("LMS file not found");

    /// <summary>Stores the bytes under a new random key and returns the key.</summary>
    public async Task<string> PutAsync(byte[] bytes, CancellationToken ct = default)
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        await storage.WriteAsync(ObjectName(key), bytes, ct);
        return key;
    }

    /// <summary>Puts a file back under its own key (a backup restore), replacing any file already stored under it.</summary>
    public async Task RestoreAsync(string key, byte[] bytes, CancellationToken ct = default)
    {
        var name = ObjectName(key);
        await storage.RemoveAsync([name], ct);
        await storage.WriteAsync(name, bytes, ct);
    }

    public async Task<byte[]> GetAsync(string key, CancellationToken ct = default) =>
        await storage.ReadAsync(ObjectName(key), ct) ?? throw HttpException.NotFound("LMS file is missing from storage");

    /// <summary>Removes a stored file; nothing happens for no key or a key that is not one of ours.</summary>
    public async Task RemoveAsync(string? key, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(key) || !SafeKey().IsMatch(key)) return;
        await storage.RemoveAsync([ObjectName(key)], ct);
    }
}
