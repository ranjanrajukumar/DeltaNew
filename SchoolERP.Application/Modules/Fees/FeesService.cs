using System.Globalization;
using System.Text.Json.Nodes;
using SchoolERP.Application.Common.Crud;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Helpers;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Fees;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Fees;

/// <summary>
/// Fee charges, payments, receipts, refunds, discounts/fines and late fines (the Node app's finance/fees.service.js,
/// adjustments.service.js and paymentRules.js). Money is worked in whole cents (utils/money.js) so it never drifts.
/// </summary>
public sealed class FeesService(
    IFeeRepository fees, IPaymentRepository payments, IBookkeepingRepository bookkeeping,
    IFeeBilling billing, ISettingsReader settings, IUnitOfWork unitOfWork) : IFeesService
{
    /// <summary>FEE_FIELDS: what a request may write on a fee.</summary>
    private static readonly string[] FeeFields = ["studentId", "title", "amount", "dueDate"];

    /// <summary>Every payment method there is; which ones the school takes is set under Settings → Payments.</summary>
    private static readonly string[] Methods = ["cash", "card", "upi", "bank"];

    private const string LateFeeReason = "Late fee";

    // ---------------------------------------------------------------- money helpers (utils/money.js)

    /// <summary>Math.round(Number(value) * 100); null when the value is not a number.</summary>
    private static long? ToCents(double? value) =>
        value is { } d && double.IsFinite(d) ? (long)Math.Floor(d * 100 + 0.5) : null;

    private static long ToCents(decimal value) => (long)Math.Floor(value * 100 + 0.5m);

    private static decimal FromCents(long cents) => cents / 100m;

    /// <summary>fromCents(c) as text, as it appears inside error messages ("1500.00").</summary>
    private static string Money(long cents) => FromCents(cents).ToString("0.00", CultureInfo.InvariantCulture);

    private static long PositiveCents(decimal? amount, string label)
    {
        var cents = ToCents((double?)amount);
        if (cents is not { } c || c <= 0) throw HttpException.BadRequest($"{label} must be greater than zero");
        return c;
    }

    private static string RequireReason(string? sent)
    {
        var reason = (sent ?? "").Trim();
        if (reason == "") throw HttpException.BadRequest("A reason is required");
        return reason;
    }

    /// <summary>paid / partial / overdue / unpaid, derived from the amounts and due date.</summary>
    private static string FeeStatus(long amount, long paid, DateOnly? dueDate)
    {
        if (paid >= amount) return "paid";
        if (dueDate is { } due && due < Clock.Today()) return "overdue";
        return paid > 0 ? "partial" : "unpaid";
    }

    private static JsonObject ShapeFee(Fee fee)
    {
        var student = fee.Student!;
        var o = JsonDefaults.ToJsonObject(fee);
        o.Remove("Student");
        var amount = ToCents(fee.Amount);
        var paid = ToCents(fee.PaidAmount);
        o["studentName"] = $"{student.FirstName} {student.LastName}";
        o["admissionNo"] = student.AdmissionNo;
        o["classId"] = student.ClassId;
        o["balance"] = FromCents(amount - paid);
        o["status"] = FeeStatus(amount, paid, fee.DueDate);
        return o;
    }

    // ---------------------------------------------------------------- fees

    public async Task<List<JsonObject>> ListAsync(int? studentId, int? classId, string? status, CancellationToken ct = default)
    {
        var rows = (await fees.ListWithStudentAsync(studentId, classId, ct)).Select(ShapeFee);
        return (string.IsNullOrEmpty(status) ? rows : rows.Where(f => (string?)f["status"] == status)).ToList();
    }

    public async Task<int> CreateAsync(FeeRequestDto request, CancellationToken ct = default)
    {
        if (request.StudentId is null or 0 || string.IsNullOrEmpty(request.Title) || request.Amount is null)
            throw HttpException.BadRequest("Student, title and amount are required");
        var fee = new Fee();
        CrudService.Apply(request, FeeFields, fee);
        fees.Add(fee);
        await unitOfWork.SaveChangesAsync(ct);
        return fee.Id;
    }

    public async Task<object> GenerateForClassAsync(FeeGenerateRequestDto request, CancellationToken ct = default)
    {
        if (request.ClassId is not { } classId || classId == 0) throw HttpException.BadRequest("Class is required");
        if (!await fees.ClassExistsAsync(classId, ct)) throw HttpException.NotFound("Class not found");

        var structureId = request.StructureId is { } s && s != 0 ? s : (int?)null;
        var items = await fees.StructureItemsAsync(classId, structureId, ct);
        if (items.Count == 0) throw HttpException.BadRequest("This class has no fee structure items");

        var ids = await fees.ActiveStudentIdsAsync(classId, ct);
        int created = 0, skipped = 0;
        await unitOfWork.InTransactionAsync(async () =>
        {
            foreach (var item in items)
            {
                var (c, s) = await billing.BillStudentsAsync(ids, item.Title, item.Amount, item.DueDate, ct);
                created += c;
                skipped += s;
            }
            return true;
        }, ct);
        return new { students = ids.Count, created, skipped };
    }

    /// <summary>
    /// Edits a fee's title or due date. The student cannot be changed (it would move payments to someone else), and once a
    /// payment exists the amount can only change through discounts and fines, which leave a record.
    /// </summary>
    public Task<bool> UpdateAsync(int id, FeeRequestDto request, CancellationToken ct = default) => unitOfWork.InTransactionAsync(async () =>
    {
        var fee = await fees.LockAsync(id, ct);
        if (fee is null) return false;
        // Number(data.studentId) !== fee.studentId ('' and null count as 0)
        if (request.StudentId is not null && (request.StudentId ?? 0) != fee.StudentId)
            throw HttpException.Conflict("A fee cannot be moved to another student; delete it and bill the right student");
        if (request.Amount is not null
            && (request.Amount is { } amount ? ToCents((double)amount) : 0) != ToCents(fee.Amount)
            && (ToCents(fee.PaidAmount) > 0 || await fees.HasPaymentsAsync(id, ct)))
            throw HttpException.Conflict("This fee has payments; use a discount or fine to change its amount");
        CrudService.Apply(request, ["title", "amount", "dueDate"], fee);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }, ct);

    /// <summary>Deleting a fee also deletes its payments and refunds, so any fee with payment history is kept for the books.</summary>
    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) => unitOfWork.InTransactionAsync(async () =>
    {
        var fee = await fees.LockAsync(id, ct);
        if (fee is null) return false;
        if (ToCents(fee.PaidAmount) > 0 || await fees.HasPaymentsAsync(id, ct))
            throw HttpException.Conflict("This fee has payments (or refunded payments) and cannot be deleted");
        fees.Remove(fee);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }, ct);

    // ---------------------------------------------------------------- payments

    /// <summary>
    /// Records a payment against a fee. The fee row is locked so two cashiers paying at the same moment cannot overpay it.
    /// Receipt numbers are derived from the payment id.
    /// </summary>
    public async Task<Payment> RecordPaymentAsync(int feeId, FeePaymentRequestDto request, int receivedBy, CancellationToken ct = default)
    {
        var cents = ToCents((double?)request.Amount);
        if (cents is not { } c || c <= 0) throw HttpException.BadRequest("Payment amount must be greater than zero");
        var method = request.Method is not null ? request.Method : "cash"; // a default only when the field is missing
        if (method is null || !Methods.Contains(method)) throw HttpException.BadRequest("Payment method is invalid");
        if (!await settings.GetFlagAsync($"payment.allow{char.ToUpperInvariant(method[0])}{method[1..]}", ct))
            throw HttpException.BadRequest($"The school does not accept {method} payments (see Settings → Payments)");
        var partialAllowed = await settings.GetFlagAsync("payment.allowPartial", ct);
        var prefix = await settings.GetStringAsync("payment.receiptPrefix", ct);
        DateOnly paidOn = Clock.Today();
        if (request.PaidOn is { } sentPaidOn) paidOn = sentPaidOn; // '' or null: today

        return await unitOfWork.InTransactionAsync(async () =>
        {
            var fee = await fees.LockAsync(feeId, ct) ?? throw HttpException.NotFound("Fee not found");

            var balance = ToCents(fee.Amount) - ToCents(fee.PaidAmount);
            if (c > balance) throw HttpException.Conflict($"Payment exceeds the balance of {Money(balance)}");
            if (!partialAllowed && c != balance)
                throw HttpException.Conflict($"Part payments are switched off: pay the full balance of {Money(balance)}");

            var payment = new Payment
            {
                FeeId = feeId,
                Amount = FromCents(c),
                Method = method,
                PaidOn = paidOn,
                ReceivedBy = receivedBy,
                ReceiptNo = $"TMP-{Guid.NewGuid():N}"[..24],
            };
            payments.Add(payment);
            await unitOfWork.SaveChangesAsync(ct);
            payment.ReceiptNo = $"{prefix}-{payment.Id:D6}";
            fee.PaidAmount = FromCents(ToCents(fee.PaidAmount) + c);
            await unitOfWork.SaveChangesAsync(ct);
            return payment;
        }, ct);
    }

    public Task<List<Payment>> PaymentsOfFeeAsync(int feeId, CancellationToken ct = default) => payments.ForFeeAsync(feeId, ct);

    public async Task<object?> ReceiptAsync(int paymentId, CancellationToken ct = default)
    {
        var payment = await payments.WithReceiptDetailsAsync(paymentId, ct);
        if (payment is null) return null;
        var fee = payment.Fee!;
        var student = fee.Student!;
        return new
        {
            receiptNo = payment.ReceiptNo,
            paidOn = payment.PaidOn,
            method = payment.Method,
            amount = payment.Amount,
            fee = new
            {
                id = fee.Id,
                title = fee.Title,
                amount = fee.Amount,
                paidAmount = fee.PaidAmount,
                balance = FromCents(ToCents(fee.Amount) - ToCents(fee.PaidAmount)),
            },
            student = new
            {
                id = student.Id,
                admissionNo = student.AdmissionNo,
                name = $"{student.FirstName} {student.LastName}",
                className = student.SchoolClass is { } k ? $"{k.Name}-{k.Section}" : null,
            },
        };
    }

    public async Task<List<object>> PaymentHistoryAsync(int? studentId, CancellationToken ct = default) =>
        (await payments.HistoryAsync(studentId, ct)).Select(p =>
        {
            var refunded = p.Refunds.Sum(r => ToCents(r.Amount));
            return (object)new
            {
                id = p.Id,
                receiptNo = p.ReceiptNo,
                paidOn = p.PaidOn,
                method = p.Method,
                amount = p.Amount,
                refunded = FromCents(refunded),
                refundable = FromCents(ToCents(p.Amount) - refunded),
                feeTitle = p.Fee!.Title,
                studentName = $"{p.Fee.Student!.FirstName} {p.Fee.Student.LastName}",
                admissionNo = p.Fee.Student.AdmissionNo,
            };
        }).ToList();

    /// <summary>
    /// Refunds part or all of a payment. The fee's paid amount goes back down so the balance is owed again; total refunds on
    /// one payment can never exceed what was paid.
    /// </summary>
    public async Task<int> RefundAsync(int paymentId, FeeRefundRequestDto request, int userId, CancellationToken ct = default)
    {
        var cents = PositiveCents(request.Amount, "Refund amount");
        var why = RequireReason(request.Reason);

        return await unitOfWork.InTransactionAsync(async () =>
        {
            var payment = await payments.LockAsync(paymentId, ct) ?? throw HttpException.NotFound("Payment not found");
            var fee = await fees.LockAsync(payment.FeeId, ct) ?? throw HttpException.NotFound("Fee not found");

            var refunded = (await payments.RefundedAmountsAsync(paymentId, ct)).Sum(ToCents);
            var refundable = ToCents(payment.Amount) - refunded;
            if (cents > refundable) throw HttpException.Conflict($"Only {Money(refundable)} of this payment can still be refunded");

            fee.PaidAmount = FromCents(ToCents(fee.PaidAmount) - cents);
            var row = new Refund { PaymentId = paymentId, Amount = FromCents(cents), Reason = why, RefundedOn = Clock.Today(), CreatedBy = userId };
            payments.AddRefund(row);
            await unitOfWork.SaveChangesAsync(ct);
            return row.Id;
        }, ct);
    }

    // ---------------------------------------------------------------- discounts, fines, late fees

    /// <summary>
    /// Discounts/scholarships lower a fee and fines raise it. The fee amount itself changes, and every change is kept in
    /// fee_adjustments. A discount can never push the amount below what is already paid.
    /// </summary>
    public async Task<int> AdjustAsync(int feeId, FeeAdjustmentRequestDto request, int userId, CancellationToken ct = default)
    {
        var kind = request.Kind;
        if (kind is not ("discount" or "fine")) throw HttpException.BadRequest("Kind must be discount or fine");
        var cents = PositiveCents(request.Amount, "Amount");
        var why = RequireReason(request.Reason);

        return await unitOfWork.InTransactionAsync(async () =>
        {
            var fee = await fees.LockAsync(feeId, ct) ?? throw HttpException.NotFound("Fee not found");
            var total = ToCents(fee.Amount);
            var next = kind == "discount" ? total - cents : total + cents;
            if (next < ToCents(fee.PaidAmount))
                throw HttpException.Conflict("A discount cannot reduce the fee below what has already been paid");

            fee.Amount = FromCents(next);
            var row = new FeeAdjustment { FeeId = feeId, Kind = kind, Amount = FromCents(cents), Reason = why, CreatedBy = userId };
            fees.AddAdjustment(row);
            await unitOfWork.SaveChangesAsync(ct);
            return row.Id;
        }, ct);
    }

    public Task<List<FeeAdjustment>> AdjustmentsAsync(int? feeId, CancellationToken ct = default) => fees.AdjustmentsAsync(feeId, ct);

    /// <summary>Adds a flat late fee to every overdue, unsettled fee that has not been charged one before (so it never stacks).</summary>
    public async Task<object> ApplyLateFinesAsync(FeeLateFinesRequestDto request, int userId, CancellationToken ct = default)
    {
        var cents = PositiveCents(request.Amount, "Late fee");
        return await unitOfWork.InTransactionAsync(async () =>
        {
            var overdue = await fees.LockOverdueUnsettledAsync(Clock.Today(), ct);
            var charged = (await fees.FeesFinedForAsync(LateFeeReason, overdue.Select(f => f.Id).ToList(), ct)).ToHashSet();

            var applied = 0;
            foreach (var fee in overdue.Where(f => !charged.Contains(f.Id)))
            {
                fee.Amount = FromCents(ToCents(fee.Amount) + cents);
                fees.AddAdjustment(new FeeAdjustment { FeeId = fee.Id, Kind = "fine", Amount = FromCents(cents), Reason = LateFeeReason, CreatedBy = userId });
                applied++;
            }
            await unitOfWork.SaveChangesAsync(ct);
            return (object)new { applied, skipped = overdue.Count - applied };
        }, ct);
    }

    // ---------------------------------------------------------------- lists for the crud routes

    public async Task<List<object>> StructuresAsync(CancellationToken ct = default) =>
        (await fees.StructuresWithClassAsync(ct)).Select(r => (object)new
        {
            id = r.Id,
            classId = r.ClassId,
            title = r.Title,
            amount = r.Amount,
            dueDate = r.DueDate,
            className = $"{r.SchoolClass?.Name}-{r.SchoolClass?.Section}",
        }).ToList();

    public Task<List<Expense>> ExpensesAsync(CancellationToken ct = default) => bookkeeping.ExpensesAsync(ct);

    public Task<List<Income>> IncomeAsync(CancellationToken ct = default) => bookkeeping.IncomeAsync(ct);
}
