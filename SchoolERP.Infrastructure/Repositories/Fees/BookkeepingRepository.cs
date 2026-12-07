using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Domain.Entities;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

public sealed class BookkeepingRepository(ApplicationDbContext db) : IBookkeepingRepository
{
    public Task<List<Expense>> ExpensesAsync(CancellationToken ct = default) =>
        db.Set<Expense>().AsNoTracking().OrderByDescending(e => e.SpentOn).ThenByDescending(e => e.Id).ToListAsync(ct);

    public Task<List<Income>> IncomeAsync(CancellationToken ct = default) =>
        db.Set<Income>().AsNoTracking().OrderByDescending(e => e.ReceivedOn).ThenByDescending(e => e.Id).ToListAsync(ct);
}
