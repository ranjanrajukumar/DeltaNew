using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;

namespace SchoolERP.Infrastructure.Repositories.Queries;

public sealed class ReportQueryRepository(IDapperContext dapper) : QueryRepository(dapper), IReportQueryRepository
{
    // The class as Node's cls(): "name-section", '' when there is none.
    private const string ClassName = "ISNULL(c.name + '-' + c.section, '')";

    private static readonly Dictionary<string, string> Sql = new()
    {
        ["students"] = $"""
            SELECT s.admission_no AS admissionNo, s.roll_no AS rollNo, s.first_name AS firstName, s.middle_name AS middleName,
                   s.last_name AS lastName, CONVERT(varchar(10), s.dob, 23) AS dob, s.gender AS gender,
                   CONVERT(varchar(10), s.admission_date, 23) AS admissionDate, {ClassName} AS class,
                   s.father_name AS fatherName, s.father_phone AS fatherPhone, s.mother_name AS motherName, s.mother_phone AS motherPhone,
                   s.guardian_name AS guardianName, s.guardian_phone AS guardianPhone, s.guardian_email AS guardianEmail,
                   s.email AS email, s.phone AS phone, s.address AS address, s.city AS city, s.state AS state, s.pincode AS pincode,
                   s.nationality AS nationality, s.religion AS religion, s.category AS category, s.previous_school AS previousSchool,
                   s.status AS status
            FROM students s
            LEFT JOIN classes c ON c.id = s.class_id AND c.delstatus = 0
            WHERE s.delstatus = 0
            ORDER BY s.admission_no
            """,
        ["staff"] = """
            SELECT staff_no AS staffNo, first_name AS firstName, middle_name AS middleName, last_name AS lastName, gender AS gender,
                   designation AS designation, phone AS phone, email AS email, CONVERT(varchar(10), join_date, 23) AS joinDate,
                   qualification AS qualification, experience_years AS experienceYears, employment_type AS employmentType, status AS status
            FROM staff
            WHERE delstatus = 0
            ORDER BY staff_no
            """,
        ["fees"] = """
            SELECT s.admission_no AS admissionNo, s.first_name + ' ' + s.last_name AS student, f.title AS title, f.amount AS amount,
                   f.paid_amount AS paidAmount, f.amount - f.paid_amount AS balance, CONVERT(varchar(10), f.due_date, 23) AS dueDate
            FROM fees f
            JOIN students s ON s.id = f.student_id AND s.delstatus = 0
            WHERE f.delstatus = 0
            ORDER BY f.id
            """,
        ["payments"] = """
            SELECT p.receipt_no AS receiptNo, CONVERT(varchar(10), p.paid_on, 23) AS paidOn, s.admission_no AS admissionNo,
                   s.first_name + ' ' + s.last_name AS student, f.title AS title, p.amount AS amount, p.method AS method
            FROM payments p
            JOIN fees f ON f.id = p.fee_id AND f.delstatus = 0
            JOIN students s ON s.id = f.student_id AND s.delstatus = 0
            WHERE p.delstatus = 0
            ORDER BY p.id
            """,
        ["books"] = """
            SELECT title AS title, author AS author, isbn AS isbn, copies AS copies, available AS available
            FROM books
            WHERE delstatus = 0
            ORDER BY title
            """,
        ["inventory"] = """
            SELECT name AS name, unit AS unit, quantity AS quantity, reorder_level AS reorderLevel
            FROM inventory_items
            WHERE delstatus = 0
            ORDER BY name
            """,
        // paranoid: false in Node: withdrawn (deleted) applications are included
        ["admissions"] = $"""
            SELECT a.applicant_name AS applicantName, CONVERT(varchar(10), a.dob, 23) AS dob, a.gender AS gender,
                   a.guardian_name AS guardianName, a.guardian_phone AS guardianPhone, {ClassName} AS class,
                   a.status AS status, a.source AS source
            FROM admissions a
            LEFT JOIN classes c ON c.id = a.class_id AND c.delstatus = 0
            ORDER BY a.id
            """,
    };

    public async Task<List<Dictionary<string, object?>>> DatasetRowsAsync(string dataset, CancellationToken ct = default)
    {
        if (!Sql.TryGetValue(dataset, out var sql)) return [];
        var rows = await QueryAsync<dynamic>(sql, null, ct);
        return rows.Select(r => ((IDictionary<string, object?>)r).ToDictionary(kv => kv.Key, kv => Value(kv.Value))).ToList();
    }

    /// <summary>A database value as a report value: numbers as doubles, DBNull as null, everything else as is.</summary>
    private static object? Value(object? v) => v switch
    {
        null or DBNull => null,
        decimal m => (object)(double)m,
        int i => (double)i,
        long l => (double)l,
        short s => (double)s,
        byte b => (double)b,
        float f => (double)f,
        _ => v,
    };
}
