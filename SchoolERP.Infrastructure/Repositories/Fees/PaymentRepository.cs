using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class PaymentRepository(ApplicationDbContext db) : Repository<Payment>(db), IPaymentRepository
{
    public Task<Payment?> LockAsync(int id, CancellationToken ct = default) =>
        Set.FromSql($"SELECT * FROM payments WITH (UPDLOCK, ROWLOCK) WHERE id = {id}").FirstOrDefaultAsync(ct);

    public Task<List<Payment>> ForFeeAsync(int feeId, CancellationToken ct = default) =>
        Read.Where(p => p.FeeId == feeId).OrderByDescending(p => p.Id).ToListAsync(ct);

    public Task<Payment?> WithReceiptDetailsAsync(int id, CancellationToken ct = default) =>
        Read.Include(p => p.Fee).ThenInclude(f => f!.Student).ThenInclude(s => s!.SchoolClass)
            .FirstOrDefaultAsync(p => p.Id == id && p.Fee != null && p.Fee.Student != null, ct);

    public Task<List<Payment>> HistoryAsync(int? studentId, CancellationToken ct = default) =>
        Read.Include(p => p.Fee).ThenInclude(f => f!.Student)
            .Include(p => p.Refunds)
            .Where(p => p.Fee != null && p.Fee.Student != null && (studentId == null || p.Fee.StudentId == studentId))
            .OrderByDescending(p => p.Id)
            .AsSplitQuery()
            .ToListAsync(ct);

    public Task<List<decimal>> RefundedAmountsAsync(int paymentId, CancellationToken ct = default) =>
        Db.Set<Refund>().Where(r => r.PaymentId == paymentId).Select(r => r.Amount).ToListAsync(ct);

    public void AddRefund(Refund refund) => Db.Set<Refund>().Add(refund);
}
