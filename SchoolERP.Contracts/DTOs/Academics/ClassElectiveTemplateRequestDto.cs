using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Academics;

public sealed record ClassElectiveTemplateRequestDto(List<int>? ClassIds);
