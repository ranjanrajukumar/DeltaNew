using SchoolERP.Contracts.DTOs.Students;

namespace SchoolERP.Contracts.DTOs.Admissions;

/// <summary>
/// The admissions form body shared by the office admission record, the enquiry form, the student application form (drafts and
/// submit) and the website's public enquiry: the applicant's registration columns, the office/pipeline fields, the extra details
/// kept in record_extras (EnquiryFields.All), the family's choices and the submit consent. A null (or missing) field is left alone.
/// Dates and numbers are text so the services keep their own validation messages and '' still clears a value.
/// Declared as init properties: System.Text.Json allows at most 64 constructor parameters.
/// </summary>
public sealed record AdmissionFormRequestDto
{
    // ---------- applicant (registration columns) ----------
    public string? ApplicantName { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Dob { get; init; }
    public string? Gender { get; init; }
    public string? GuardianName { get; init; }
    public string? GuardianPhone { get; init; }
    public int? ClassId { get; init; }
    public string? MiddleName { get; init; }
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
    public string? PreviousPercent { get; init; }

    // ---------- office and pipeline ----------
    public string? Remarks { get; init; }
    public string? Source { get; init; }
    public string? ReferredBy { get; init; }
    public string? AcademicYear { get; init; }
    public string? FollowUpOn { get; init; }
    public string? VisitOn { get; init; }
    public string? EnquiryOn { get; init; }
    public string? PreferredContact { get; init; }
    public string? FollowUpType { get; init; }
    public string? FollowUpNote { get; init; }
    public int? AssignedToId { get; init; }

    // ---------- extra details (record_extras, EnquiryFields.All) ----------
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
    public string? Locality { get; init; }
    public string? Tehsil { get; init; }
    public string? Thana { get; init; }
    public string? District { get; init; }
    public string? Country { get; init; }
    public string? Landline { get; init; }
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
    public List<QualificationRowDto?>? Qualifications { get; init; }
    public string? FatherDob { get; init; }
    public string? MotherDob { get; init; }
    public string? FatherDom { get; init; }
    public string? MotherDom { get; init; }
    public string? FatherQualification { get; init; }
    public string? MotherQualification { get; init; }
    public string? FatherQualPercent { get; init; }
    public string? MotherQualPercent { get; init; }
    public string? FatherDesignation { get; init; }
    public string? MotherDesignation { get; init; }
    public string? FatherJobType { get; init; }
    public string? MotherJobType { get; init; }
    public string? FatherOrgType { get; init; }
    public string? MotherOrgType { get; init; }
    public string? FatherIncome { get; init; }
    public string? MotherIncome { get; init; }
    public string? FatherEmail { get; init; }
    public string? MotherEmail { get; init; }
    public string? EmergencyPhone { get; init; }
    public string? EmergencyEmail { get; init; }
    public string? OfficialPhone { get; init; }
    public string? OfficialEmail { get; init; }
    public string? AlternatePhone { get; init; }
    public string? AlternateEmail { get; init; }
    public string? LocalGuardianName { get; init; }
    public string? LocalGuardianAddress { get; init; }
    public string? LocalGuardianDesignation { get; init; }
    public string? LocalGuardianRelation { get; init; }
    public string? LocalGuardianPhone { get; init; }
    public string? LocalGuardianEmail { get; init; }
    public bool? OtherTransport { get; init; }
    public bool? OtherHostel { get; init; }
    public bool? OtherMess { get; init; }
    public string? IncRegNo { get; init; }
    public string? LocalGuardianJobType { get; init; }
    public string? LocalGuardianOccupation { get; init; }
    public string? LocalGuardianDepartment { get; init; }
    public string? LocalGuardianWorkPlace { get; init; }
    public string? LocalGuardianLandline { get; init; }
    public string? LocalGuardianAadhaar { get; init; }
    public string? LocalGuardianPan { get; init; }
    public string? SubStatus { get; init; }
    public string? AdmThrough { get; init; }
    public string? FeeCategory { get; init; }
    public string? AdmUnder { get; init; }
    public string? SerialNo { get; init; }
    public string? AccId { get; init; }
    public string? EnrollNo { get; init; }
    public string? PenId { get; init; }
    public string? ApaarId { get; init; }
    public string? Doj { get; init; }
    public bool? Migrated { get; init; }
    public bool? ConfirmStatus { get; init; }
    public bool? ProvisionalAdm { get; init; }
    public string? ProvisionalRemark { get; init; }
    public bool? ReAdmission { get; init; }
    public List<SiblingRowDto?>? Siblings { get; init; }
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

    // ---------- application form ----------
    /// <summary>Electives, activities, transport, hostel and fee group the family picked.</summary>
    public AdmissionChoicesDto? Choices { get; init; }
    /// <summary>Submit only: the family confirms the details and agrees to be contacted.</summary>
    public bool? Consent { get; init; }
}
