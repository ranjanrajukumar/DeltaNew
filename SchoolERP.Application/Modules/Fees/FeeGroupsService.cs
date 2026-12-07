using SchoolERP.Application.Common.Crud;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Fees;
using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Modules.Fees;

/// <summary>Fee groups: reusable bundles of fee items (e.g. "Boarding pack") applied to a class in one step (finance/feeGroups.service.js).</summary>
public sealed class FeeGroupsService(IFeeGroupRepository groups, IFeeRepository fees, IFeeBilling billing, IUnitOfWork unitOfWork) : IFeeGroupsService
{
    public async Task<List<object>> ListAsync(CancellationToken ct = default) =>
        (await groups.ListWithItemsAsync(ct)).Select(g => (object)new
        {
            id = g.Id,
            name = g.Name,
            description = g.Description,
            items = g.FeeGroupItems.Select(i => new { id = i.Id, title = i.Title, amount = i.Amount, dueDate = i.DueDate }),
            total = g.FeeGroupItems.Sum(i => Math.Round(i.Amount * 100, MidpointRounding.AwayFromZero)) / 100,
        }).ToList();

    public async Task<int> SaveAsync(int? id, FeeGroupRequestDto request, CancellationToken ct = default)
    {
        var name = (request.Name ?? "").Trim();
        if (name == "") throw HttpException.BadRequest("Group name is required");
        var description = string.IsNullOrEmpty(request.Description) ? null : request.Description;
        if (id is null)
        {
            var created = new FeeGroup { Name = name, Description = description };
            groups.Add(created);
            await unitOfWork.SaveChangesAsync(ct);
            return created.Id;
        }
        var group = await groups.FindAsync(id.Value, ct) ?? throw HttpException.NotFound("Fee group not found");
        group.Name = name;
        group.Description = description;
        await unitOfWork.SaveChangesAsync(ct);
        return group.Id;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var group = await groups.FindAsync(id, ct) ?? throw HttpException.NotFound("Fee group not found");
        groups.Remove(group);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<int> AddItemAsync(int groupId, FeeGroupItemRequestDto request, CancellationToken ct = default)
    {
        if (!await groups.ExistsAsync(groupId, ct)) throw HttpException.NotFound("Fee group not found");
        var title = (request.Title ?? "").Trim();
        if (title == "") throw HttpException.BadRequest("Item title is required");
        if (!(request.Amount > 0)) throw HttpException.BadRequest("Amount must be above zero");
        if (await groups.ItemTitleExistsAsync(groupId, title, ct)) throw HttpException.Conflict("This group already has an item with that title");

        var item = new FeeGroupItem { GroupId = groupId, Title = title };
        CrudService.SetValue(item, "amount", request.Amount);
        if (request.DueDate is not null) CrudService.SetValue(item, "dueDate", request.DueDate);
        groups.AddItem(item);
        await unitOfWork.SaveChangesAsync(ct);
        return item.Id;
    }

    public async Task DeleteItemAsync(int groupId, int itemId, CancellationToken ct = default)
    {
        var item = await groups.FindItemAsync(groupId, itemId, ct) ?? throw HttpException.NotFound("Item not found");
        groups.RemoveItem(item);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Adds the group's items to a class's fee structure (an item whose title is already there is left alone) and, when
    /// <c>bill</c> is set, bills them to the class's active students. Billing never bills the same title twice to one student.
    /// </summary>
    public async Task<object> ApplyAsync(int groupId, FeeGroupApplyRequestDto request, CancellationToken ct = default)
    {
        var group = await groups.WithItemsAsync(groupId, ct) ?? throw HttpException.NotFound("Fee group not found");
        if (group.FeeGroupItems.Count == 0) throw HttpException.BadRequest("This group has no items");
        if (request.ClassId is not { } classId || classId == 0 || !await fees.ClassExistsAsync(classId, ct)) throw HttpException.BadRequest("Choose a class");

        int structureAdded = 0, structureSkipped = 0, billed = 0, alreadyBilled = 0, students = 0;
        await unitOfWork.InTransactionAsync(async () =>
        {
            var ids = request.Bill == true ? await fees.ActiveStudentIdsAsync(classId, ct) : [];
            students = ids.Count;
            foreach (var item in group.FeeGroupItems)
            {
                if (await fees.StructureHasTitleAsync(classId, item.Title, ct)) structureSkipped++;
                else
                {
                    fees.AddStructure(new FeeStructure { ClassId = classId, Title = item.Title, Amount = item.Amount, DueDate = item.DueDate });
                    await unitOfWork.SaveChangesAsync(ct);
                    structureAdded++;
                }
                if (ids.Count > 0)
                {
                    var (created, skipped) = await billing.BillStudentsAsync(ids, item.Title, item.Amount, item.DueDate, ct);
                    billed += created;
                    alreadyBilled += skipped;
                }
            }
            return true;
        }, ct);
        return new { structureAdded, structureSkipped, billed, alreadyBilled, students };
    }
}
