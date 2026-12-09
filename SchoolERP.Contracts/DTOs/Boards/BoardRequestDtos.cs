using System.Text.Json.Nodes;

namespace SchoolERP.Contracts.DTOs.Boards;

/// <summary>PUT /api/boards/:id { isEnabled }: anything but false switches the board on.</summary>
public sealed record BoardToggleRequestDto(bool? IsEnabled);

/// <summary>POST and PUT /api/boards/affiliations { boardId, branchId?, affiliationNo, validFrom, validTo, sourceRef, status }.</summary>
public sealed record BoardAffiliationRequestDto(
    int? BoardId, int? BranchId, string? AffiliationNo, DateOnly? ValidFrom, DateOnly? ValidTo, string? SourceRef, string? Status);

/// <summary>POST /api/boards/:id/rules { ruleType, scopeKey, effectiveYearId?, payload, sourceRef?, changeNote? }.</summary>
public sealed record BoardRuleRequestDto(
    string? RuleType, string? ScopeKey, int? EffectiveYearId, JsonNode? Payload, string? SourceRef, string? ChangeNote);

/// <summary>PUT /api/boards/rules/:ruleId/verify { sourceRef }.</summary>
public sealed record BoardRuleVerifyRequestDto(string? SourceRef);

/// <summary>PUT /api/board-registration/:studentId { registrationNo, rollNo, examYear, status }.</summary>
public sealed record BoardRegistrationRequestDto(string? RegistrationNo, string? RollNo, string? ExamYear, string? Status);
