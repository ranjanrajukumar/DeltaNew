namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// What the settings screens report about the server's own configuration (environment variables and appsettings), never the
/// secret values themselves.
/// </summary>
public interface IDeploymentInfo
{
    /// <summary>A configuration value (environment variable or appsettings key); null when unset or blank.</summary>
    string? Value(string key);

    /// <summary>The email and password the first administrator was seeded with.</summary>
    (string Email, string Password) SeededAdmin();

    /// <summary>Whether the token signing secret is still the example value ("change_me").</summary>
    bool JwtSecretIsExample();

    /// <summary>The browser apps allowed to call the API.</summary>
    IReadOnlyList<string> ClientOrigins();
}
