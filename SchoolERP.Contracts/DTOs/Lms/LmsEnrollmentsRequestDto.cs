namespace SchoolERP.Contracts.DTOs.Lms;

/// <summary>PUT /api/lms/courses/{id}/enrollments: { studentIds: [] }, the whole enrolled list (numbers, so 0 or 1.5 get the Node message).</summary>
public sealed record LmsEnrollmentsRequestDto(List<double>? StudentIds);
