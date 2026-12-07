using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Fee payments and their refunds (EF Core).</summary>
public interface IPaymentRepository : IRepository<Payment>
{
    /// <summary>The payment, tracked and row-locked (UPDLOCK) until the open transaction ends; null when there is none.</summary>
    Task<Payment?> LockAsync(int id, CancellationToken ct = default);

    /// <summary>One fee's payments, newest first (read-only).</summary>
    Task<List<Payment>> ForFeeAsync(int feeId, CancellationToken ct = default);

    /// <summary>The payment with fee, student and class loaded, for a receipt (read-only).</summary>
    Task<Payment?> WithReceiptDetailsAsync(int id, CancellationToken ct = default);

    /// <summary>Every payment (newest first), optionally of one student, with fee, student and refunds loaded (read-only).</summary>
    Task<List<Payment>> HistoryAsync(int? studentId, CancellationToken ct = default);

    /// <summary>The amounts already refunded on a payment.</summary>
    Task<List<decimal>> RefundedAmountsAsync(int paymentId, CancellationToken ct = default);

    void AddRefund(Refund refund);
}
