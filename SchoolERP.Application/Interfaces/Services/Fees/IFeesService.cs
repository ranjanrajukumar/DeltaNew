using System.Text.Json.Nodes;
using SchoolERP.Contracts.DTOs.Fees;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Services;

/// <summary>
/// Fee charges, payments, receipts, refunds, discounts/fines and late fines (the Node app's finance/fees.service.js and
/// adjustments.service.js), plus the fee structure and bookkeeping lists.
/// </summary>
public interface IFeesService
{
    /// <summary>Fees with student name, balance and status; filters studentId, classId, status (paid|partial|overdue|unpaid).</summary>
    Task<List<JsonObject>> ListAsync(int? studentId, int? classId, string? status, CancellationToken ct = default);

    /// <summary>A one-off charge: studentId, title, amount (dueDate optional). Returns the new id.</summary>
    Task<int> CreateAsync(FeeRequestDto request, CancellationToken ct = default);

    /// <summary>Bills the class's fee structure (all items or one) to every active student: { students, created, skipped }.</summary>
    Task<object> GenerateForClassAsync(FeeGenerateRequestDto request, CancellationToken ct = default);

    /// <summary>Edits title / due date (amount only while unpaid; never the student). False when the fee does not exist.</summary>
    Task<bool> UpdateAsync(int id, FeeRequestDto request, CancellationToken ct = default);

    /// <summary>Deletes a fee that has no payment history. False when the fee does not exist.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Records a payment (fee row locked): returns the payment with its receipt number.</summary>
    Task<Payment> RecordPaymentAsync(int feeId, FeePaymentRequestDto request, int receivedBy, CancellationToken ct = default);

    Task<List<Payment>> PaymentsOfFeeAsync(int feeId, CancellationToken ct = default);

    /// <summary>Everything a printed receipt needs; null when the payment does not exist.</summary>
    Task<object?> ReceiptAsync(int paymentId, CancellationToken ct = default);

    /// <summary>Every payment with refunded / refundable amounts, optionally of one student.</summary>
    Task<List<object>> PaymentHistoryAsync(int? studentId, CancellationToken ct = default);

    /// <summary>Refunds part or all of a payment { amount, reason }; returns the refund id.</summary>
    Task<int> RefundAsync(int paymentId, FeeRefundRequestDto request, int userId, CancellationToken ct = default);

    /// <summary>A discount or fine { kind, amount, reason } on one fee; returns the adjustment id.</summary>
    Task<int> AdjustAsync(int feeId, FeeAdjustmentRequestDto request, int userId, CancellationToken ct = default);

    Task<List<FeeAdjustment>> AdjustmentsAsync(int? feeId, CancellationToken ct = default);

    /// <summary>A flat late fee { amount } on every overdue fee not yet charged one: { applied, skipped }.</summary>
    Task<object> ApplyLateFinesAsync(FeeLateFinesRequestDto request, int userId, CancellationToken ct = default);

    /// <summary>Every fee structure item with its class name.</summary>
    Task<List<object>> StructuresAsync(CancellationToken ct = default);

    Task<List<Expense>> ExpensesAsync(CancellationToken ct = default);

    Task<List<Income>> IncomeAsync(CancellationToken ct = default);
}
