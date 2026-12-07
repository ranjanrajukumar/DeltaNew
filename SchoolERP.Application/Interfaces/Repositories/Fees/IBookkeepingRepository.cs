using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Expenses and other income (EF Core, read-only lists).</summary>
public interface IBookkeepingRepository
{
    /// <summary>Expenses, latest spend date first, then newest.</summary>
    Task<List<Expense>> ExpensesAsync(CancellationToken ct = default);

    /// <summary>Income, latest received date first, then newest.</summary>
    Task<List<Income>> IncomeAsync(CancellationToken ct = default);
}
