using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Exams;

/// <summary>POST /api/promotion: no toClassId graduates the students (marks them inactive).</summary>
public sealed record StudentPromotionRequestDto(int? FromClassId, int? ToClassId, List<int>? StudentIds, bool? OnlyEligible, bool? AllowCrossBoard);
