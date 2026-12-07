using SchoolERP.Application.Interfaces;
using SchoolERP.Infrastructure.Persistence;

namespace SchoolERP.Infrastructure.Repositories;

/// <summary>The request's DbContext as the save and transaction boundary.</summary>
public sealed class UnitOfWork(ApplicationDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default) => db.InTransactionAsync(work, ct);

    public void ClearTracking() => db.ChangeTracker.Clear();

    public void DiscardChanges()
    {
        foreach (var entry in db.ChangeTracker.Entries().ToList())
        {
            switch (entry.State)
            {
                case Microsoft.EntityFrameworkCore.EntityState.Added:
                    entry.State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                    break;
                case Microsoft.EntityFrameworkCore.EntityState.Modified:
                case Microsoft.EntityFrameworkCore.EntityState.Deleted:
                    entry.CurrentValues.SetValues(entry.OriginalValues);
                    entry.State = Microsoft.EntityFrameworkCore.EntityState.Unchanged;
                    break;
            }
        }
    }
}
