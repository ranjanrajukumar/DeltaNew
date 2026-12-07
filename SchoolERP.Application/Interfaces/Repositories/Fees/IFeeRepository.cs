using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Student fees and fee structures (EF Core).</summary>
public interface IFeeRepository : IRepository<Fee>
{
    /// <summary>Which of these students already have a fee with this title.</summary>
    Task<List<int>> StudentsBilledForAsync(string title, IReadOnlyCollection<int> studentIds, CancellationToken ct = default);

    /// <summary>A class's fee structure items, read-only.</summary>
    Task<List<FeeStructure>> StructureOfClassAsync(int classId, CancellationToken ct = default);

    /// <summary>Fees (newest first) with their student loaded, optionally for one student or one class (read-only).</summary>
    Task<List<Fee>> ListWithStudentAsync(int? studentId, int? classId, CancellationToken ct = default);

    /// <summary>The fee, tracked and row-locked (UPDLOCK) until the open transaction ends; null when there is none.</summary>
    Task<Fee?> LockAsync(int id, CancellationToken ct = default);

    /// <summary>Whether any payment was ever recorded against the fee.</summary>
    Task<bool> HasPaymentsAsync(int feeId, CancellationToken ct = default);

    /// <summary>Fees due before <paramref name="today"/> and not fully paid, tracked and row-locked.</summary>
    Task<List<Fee>> LockOverdueUnsettledAsync(DateOnly today, CancellationToken ct = default);

    /// <summary>Of these fees, the ones that already carry a fine with this reason.</summary>
    Task<List<int>> FeesFinedForAsync(string reason, IReadOnlyCollection<int> feeIds, CancellationToken ct = default);

    /// <summary>Adjustments newest first, all or of one fee (read-only).</summary>
    Task<List<FeeAdjustment>> AdjustmentsAsync(int? feeId, CancellationToken ct = default);

    void AddAdjustment(FeeAdjustment adjustment);

    /// <summary>Active students of a class (their ids).</summary>
    Task<List<int>> ActiveStudentIdsAsync(int classId, CancellationToken ct = default);

    Task<bool> ClassExistsAsync(int classId, CancellationToken ct = default);

    /// <summary>A class's fee structure items, all or just <paramref name="structureId"/> (read-only).</summary>
    Task<List<FeeStructure>> StructureItemsAsync(int classId, int? structureId, CancellationToken ct = default);

    /// <summary>Whether the class's fee structure already has an item with this title.</summary>
    Task<bool> StructureHasTitleAsync(int classId, string title, CancellationToken ct = default);

    void AddStructure(FeeStructure item);

    /// <summary>Every fee structure item with its class, by class then id (read-only).</summary>
    Task<List<FeeStructure>> StructuresWithClassAsync(CancellationToken ct = default);
}
