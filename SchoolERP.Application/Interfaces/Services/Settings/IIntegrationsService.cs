using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Settings;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>Which delivery providers are configured, and a test message (the Node app's settings/integrations.routes.js).</summary>
public interface IIntegrationsService
{
    /// <summary>{ providers, email, sms, defaultCountryCode, clientOrigins }: whether each credential is set, never its value.</summary>
    JsonObject Status();

    /// <summary>Sends a short test message (recorded in the communication history).</summary>
    Task<Message> TestAsync(IntegrationTestRequestDto request, CancellationToken ct = default);
}
