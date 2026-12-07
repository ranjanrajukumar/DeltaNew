namespace SchoolERP.Contracts.DTOs.Documents;

/// <summary>The school's printable identity.</summary>
public sealed record SchoolInfoDto(string Name, string Address, string Phone, string Email, string Principal);
