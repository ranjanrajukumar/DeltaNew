using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Documents;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>The ID card design (idCardDesign.service.js): colours and what the student and staff cards show, kept as the idcard.design setting.</summary>
public interface IIdCardDesignService
{
    /// <summary>What each card can show, in card order: { student: { key: label }, staff: { key: label } }.</summary>
    JsonObject Fields { get; }

    Task<IdCardDesignDto> GetAsync(CancellationToken ct = default);

    /// <summary>Checks and saves a design (anything missing falls back to the default); returns the clean copy.</summary>
    Task<IdCardDesignDto> SaveAsync(IdCardDesignDto input, CancellationToken ct = default);

    Task<IdCardDesignDto> ResetAsync(CancellationToken ct = default);
}
