namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>What the family picked on the application form: electives, activities, transport, hostel and fee group.</summary>
public sealed record AdmissionChoicesDto(
    List<int>? ElectiveIds, List<int>? ActivityIds, int? TransportRouteId, int? TransportStopId, bool? NeedsHostel, int? HostelRoomId,
    int? FeeGroupId);
