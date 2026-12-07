using Microsoft.AspNetCore.Mvc;
using SchoolERP.API.Filters;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Fees;
using SchoolERP.Domain.Entities;

namespace SchoolERP.API.Controllers;

/// <summary>/api/fee-structures (crudRouter: classId, title, amount, dueDate; the list carries the class name).</summary>
[Route("api/fee-structures")]
[RequireRole("admin", "accountant")]
public sealed class FeeStructuresController(ICrudService<FeeStructure> crud, IFeesService fees) : CrudController<FeeStructure, FeeStructureRequestDto>(crud)
{
    protected override string[] Fields => ["classId", "title", "amount", "dueDate"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await fees.StructuresAsync(ct);
}

/// <summary>/api/accounts/expenses (bookkeeping crudRouter; latest spend date first).</summary>
[Route("api/accounts/expenses")]
[RequireRole("admin", "accountant")]
public sealed class ExpensesController(ICrudService<Expense> crud, IFeesService fees) : CrudController<Expense, ExpenseRequestDto>(crud)
{
    protected override string[] Fields => ["category", "description", "amount", "spentOn", "method", "reference"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await fees.ExpensesAsync(ct);
}

/// <summary>/api/accounts/income (bookkeeping crudRouter; money received other than fees, latest first).</summary>
[Route("api/accounts/income")]
[RequireRole("admin", "accountant")]
public sealed class IncomeController(ICrudService<Income> crud, IFeesService fees) : CrudController<Income, IncomeRequestDto>(crud)
{
    protected override string[] Fields => ["source", "description", "amount", "receivedOn", "method", "reference"];
    protected override async Task<object> ListAsync(CancellationToken ct) => await fees.IncomeAsync(ct);
}

/// <summary>/api/accounts/fee-types (bookkeeping crudRouter: name, description).</summary>
[Route("api/accounts/fee-types")]
[RequireRole("admin", "accountant")]
public sealed class FeeTypesController(ICrudService<FeeType> crud) : CrudController<FeeType, FeeTypeRequestDto>(crud)
{
    protected override string[] Fields => ["name", "description"];
}
