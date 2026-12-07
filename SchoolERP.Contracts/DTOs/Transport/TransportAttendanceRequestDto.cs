namespace SchoolERP.Contracts.DTOs.Transport;

/// <summary>Boarding marks for one trip: { date, trip: morning|evening, records: [{ studentId, status: boarded|absent }] }.</summary>
public sealed record TransportAttendanceRequestDto(DateOnly? Date, string? Trip, List<TransportAttendanceItemDto?>? Records);

/// <summary>One rider's boarding mark.</summary>
public sealed record TransportAttendanceItemDto(int? StudentId, string? Status);
