using SchoolERP.Contracts.DTOs.Common;

namespace SchoolERP.Contracts.DTOs.Students;

/// <summary>
/// A student create/update body: the registration columns (StudentFields.Writable), the extra details kept in record_extras
/// (EnquiryFields.All) plus source/referredBy, and the request switches allowDuplicate, billFees (create) and allowCrossBoard (update).
/// Declared as init properties rather than a positional record: System.Text.Json allows at most 64 constructor parameters.
/// </summary>
public sealed record StudentRequestDto
{
    // ---------- registration columns ----------
    public string? AdmissionNo { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public DateOnly? Dob { get; init; }
    public string? Gender { get; init; }
    public string? GuardianName { get; init; }
    public string? GuardianPhone { get; init; }
    public int? ClassId { get; init; }
    public string? Status { get; init; }
    public string? RegistrationStatus { get; init; }
    public string? MiddleName { get; init; }
    public DateOnly? AdmissionDate { get; init; }
    public string? RollNo { get; init; }
    public string? Nationality { get; init; }
    public string? Religion { get; init; }
    public string? Category { get; init; }
    public string? MotherTongue { get; init; }
    public string? NationalId { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? Pincode { get; init; }
    public string? FatherName { get; init; }
    public string? FatherPhone { get; init; }
    public string? FatherOccupation { get; init; }
    public string? MotherName { get; init; }
    public string? MotherPhone { get; init; }
    public string? MotherOccupation { get; init; }
    public string? GuardianRelation { get; init; }
    public string? GuardianEmail { get; init; }
    public string? PreviousSchool { get; init; }
    public string? PreviousClass { get; init; }
    public string? SecondaryGuardianName { get; init; }
    public string? SecondaryGuardianPhone { get; init; }
    public string? SpecialNeeds { get; init; }
    public string? PreviousTcNo { get; init; }
    public decimal? PreviousPercent { get; init; }
    public string? Remarks { get; init; }

    // ---------- extra details: personal ----------
    public string? GrandfatherName { get; init; }
    public string? NameHindi { get; init; }
    public string? BloodGroup { get; init; }
    public string? MaritalStatus { get; init; }
    public string? Domicile { get; init; }
    public string? DomicileNo { get; init; }
    public string? PassportNo { get; init; }
    public string? Minority { get; init; }
    public string? MinorityName { get; init; }
    public bool? PhysicallyHandicapped { get; init; }
    public string? PanCard { get; init; }
    public string? Caste { get; init; }
    public string? CasteRegNo { get; init; }
    public string? SubCaste { get; init; }
    public string? BirthPlace { get; init; }
    public string? ResidenceType { get; init; }

    // ---------- extra details: permanent address ----------
    public string? Locality { get; init; }
    public string? Tehsil { get; init; }
    public string? Thana { get; init; }
    public string? District { get; init; }
    public string? Country { get; init; }
    public string? Landline { get; init; }

    // ---------- extra details: current address ----------
    public bool? SameAsPermanent { get; init; }
    public string? CurAddress { get; init; }
    public string? CurLocality { get; init; }
    public string? CurCity { get; init; }
    public string? CurTehsil { get; init; }
    public string? CurThana { get; init; }
    public string? CurDistrict { get; init; }
    public string? CurState { get; init; }
    public string? CurCountry { get; init; }
    public string? CurPincode { get; init; }
    public string? CurLandline { get; init; }
    public string? CurRemark { get; init; }

    /// <summary>Rows of { exam, board, institute, subject, medium, eduStatus, year, rollNo, marksObtained, maxMarks, percent, grade }; an array or the same array as JSON text.</summary>
    public List<QualificationRowDto?>? Qualifications { get; init; }

    // ---------- extra details: parents ----------
    public DateOnly? FatherDob { get; init; }
    public DateOnly? MotherDob { get; init; }
    public DateOnly? FatherDom { get; init; }
    public DateOnly? MotherDom { get; init; }
    public string? FatherQualification { get; init; }
    public string? MotherQualification { get; init; }
    public decimal? FatherQualPercent { get; init; }
    public decimal? MotherQualPercent { get; init; }
    public string? FatherDesignation { get; init; }
    public string? MotherDesignation { get; init; }
    public string? FatherJobType { get; init; }
    public string? MotherJobType { get; init; }
    public string? FatherOrgType { get; init; }
    public string? MotherOrgType { get; init; }
    public decimal? FatherIncome { get; init; }
    public decimal? MotherIncome { get; init; }

    // ---------- extra details: contact ----------
    public string? FatherEmail { get; init; }
    public string? MotherEmail { get; init; }
    public string? EmergencyPhone { get; init; }
    public string? EmergencyEmail { get; init; }
    public string? OfficialPhone { get; init; }
    public string? OfficialEmail { get; init; }
    public string? AlternatePhone { get; init; }
    public string? AlternateEmail { get; init; }

    // ---------- extra details: local guardian ----------
    public string? LocalGuardianName { get; init; }
    public string? LocalGuardianAddress { get; init; }
    public string? LocalGuardianDesignation { get; init; }
    public string? LocalGuardianRelation { get; init; }
    public string? LocalGuardianPhone { get; init; }
    public string? LocalGuardianEmail { get; init; }
    public string? LocalGuardianJobType { get; init; }
    public string? LocalGuardianOccupation { get; init; }
    public string? LocalGuardianDepartment { get; init; }
    public string? LocalGuardianWorkPlace { get; init; }
    public string? LocalGuardianLandline { get; init; }
    public string? LocalGuardianAadhaar { get; init; }
    public string? LocalGuardianPan { get; init; }

    // ---------- extra details: others ----------
    public bool? OtherTransport { get; init; }
    public bool? OtherHostel { get; init; }
    public bool? OtherMess { get; init; }
    public string? IncRegNo { get; init; }

    // ---------- extra details: admission ----------
    public string? SubStatus { get; init; }
    public string? AdmThrough { get; init; }
    public string? FeeCategory { get; init; }
    public string? AdmUnder { get; init; }
    public string? SerialNo { get; init; }
    public string? AccId { get; init; }
    public string? EnrollNo { get; init; }
    public string? PenId { get; init; }
    public string? ApaarId { get; init; }
    public DateOnly? Doj { get; init; }
    public bool? Migrated { get; init; }
    public bool? ConfirmStatus { get; init; }
    public bool? ProvisionalAdm { get; init; }
    public string? ProvisionalRemark { get; init; }
    public bool? ReAdmission { get; init; }

    /// <summary>Rows of { type, admissionNo, name, className }; an array or the same array as JSON text.</summary>
    public List<SiblingRowDto?>? Siblings { get; init; }

    // ---------- extra details: official (office use) ----------
    public string? FormStatus { get; init; }
    public string? SourceSpecify { get; init; }
    public string? SubCategory { get; init; }
    public string? ApplFormNo { get; init; }
    public string? Place { get; init; }
    public bool? LateralEntry { get; init; }
    public bool? ProspectusGiven { get; init; }
    public string? ProgramType { get; init; }
    public bool? ResultAwaited { get; init; }
    public string? Priority { get; init; }
    public string? ReferenceOf { get; init; }
    public string? ScholarshipEligibility { get; init; }
    public bool? PhysicallyVisited { get; init; }
    public string? StudyType { get; init; }
    public string? Specialization { get; init; }

    // ---------- lead details ----------
    public string? Source { get; init; }
    public string? ReferredBy { get; init; }

    // ---------- request switches ----------
    /// <summary>Create: register even when a student with the same name and date of birth exists.</summary>
    public bool? AllowDuplicate { get; init; }

    /// <summary>Create: bill the class fee structure.</summary>
    public bool? BillFees { get; init; }

    /// <summary>Update: allow moving to a class of another board.</summary>
    public bool? AllowCrossBoard { get; init; }
}
