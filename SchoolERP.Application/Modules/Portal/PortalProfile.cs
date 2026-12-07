namespace SchoolERP.Application.Modules.Portal;

/// <summary>
/// What a student (or parent) can read about the student, section by section (portal.routes.js PROFILE): [label, field] where a
/// field is a student column or one of the detailed particulars kept as record extras; "$class" and "$currentAddress" are computed.
/// </summary>
internal static class PortalProfile
{
    public static readonly (string Title, (string Label, string Field)[] Rows)[] Sections =
    [
        ("School",
        [
            ("Admission no", "admissionNo"), ("Class", "$class"), ("Roll no", "rollNo"), ("Date of admission", "admissionDate"),
            ("Date of joining", "doj"), ("Enrollment no", "enrollNo"), ("PEN ID", "penId"), ("APAAR ID", "apaarId"),
            ("Admitted through", "admThrough"), ("Admitted under", "admUnder"), ("Fee category", "feeCategory"), ("Status", "subStatus"),
        ]),
        ("Personal",
        [
            ("Name in Hindi", "nameHindi"), ("Date of birth", "dob"), ("Gender", "gender"), ("Blood group", "bloodGroup"),
            ("Nationality", "nationality"), ("Religion", "religion"), ("Category", "category"), ("Caste", "caste"), ("Sub caste", "subCaste"),
            ("Caste reg. no", "casteRegNo"), ("Minority", "minority"), ("Mother tongue", "motherTongue"), ("Birth place", "birthPlace"),
            ("Domicile", "domicile"), ("Domicile no", "domicileNo"), ("Residence type", "residenceType"), ("Aadhaar no", "nationalId"),
            ("PAN card", "panCard"), ("Passport no", "passportNo"), ("Physically handicapped", "physicallyHandicapped"),
        ]),
        ("Parents",
        [
            ("Father's name", "fatherName"), ("Father's date of birth", "fatherDob"), ("Father's qualification", "fatherQualification"),
            ("Father's occupation", "fatherOccupation"), ("Father's designation", "fatherDesignation"), ("Father's mobile", "fatherPhone"),
            ("Father's email", "fatherEmail"), ("Mother's name", "motherName"), ("Mother's date of birth", "motherDob"),
            ("Mother's qualification", "motherQualification"), ("Mother's occupation", "motherOccupation"),
            ("Mother's designation", "motherDesignation"), ("Mother's mobile", "motherPhone"), ("Mother's email", "motherEmail"),
            ("Grandfather's name", "grandfatherName"),
        ]),
        ("Guardian and emergency contacts",
        [
            ("Guardian", "guardianName"), ("Relation", "guardianRelation"), ("Guardian phone", "guardianPhone"), ("Guardian email", "guardianEmail"),
            ("Secondary guardian", "secondaryGuardianName"), ("Secondary phone", "secondaryGuardianPhone"), ("Emergency mobile", "emergencyPhone"),
            ("Emergency email", "emergencyEmail"), ("Alternate mobile", "alternatePhone"), ("Alternate email", "alternateEmail"),
        ]),
        ("Local guardian",
        [
            ("Name", "localGuardianName"), ("Relation", "localGuardianRelation"), ("Phone", "localGuardianPhone"), ("Email", "localGuardianEmail"),
            ("Occupation", "localGuardianOccupation"), ("Place of work", "localGuardianWorkPlace"), ("Address", "localGuardianAddress"),
        ]),
        ("Contact",
        [
            ("Student email", "email"), ("Student mobile", "phone"), ("Official email", "officialEmail"), ("Official mobile", "officialPhone"),
        ]),
        ("Permanent address",
        [
            ("Address", "address"), ("Locality", "locality"), ("City", "city"), ("Tehsil", "tehsil"), ("Thana", "thana"), ("District", "district"),
            ("State", "state"), ("Country", "country"), ("Pin", "pincode"), ("Landline", "landline"),
        ]),
        ("Current address",
        [
            ("Address", "$currentAddress"), ("Locality", "curLocality"), ("City", "curCity"), ("Tehsil", "curTehsil"), ("Thana", "curThana"),
            ("District", "curDistrict"), ("State", "curState"), ("Country", "curCountry"), ("Pin", "curPincode"), ("Landline", "curLandline"),
        ]),
        ("Previous school",
        [
            ("School", "previousSchool"), ("Class last attended", "previousClass"), ("Transfer certificate no", "previousTcNo"),
            ("Last result (%)", "previousPercent"),
        ]),
    ];
}
