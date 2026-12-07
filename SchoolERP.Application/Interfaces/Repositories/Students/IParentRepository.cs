using SchoolERP.Domain.Entities;

namespace SchoolERP.Application.Interfaces.Repositories;

/// <summary>Parent profiles (parents) and the children linked to them (parent_students).</summary>
public interface IParentRepository : IRepository<Parent>
{
    /// <summary>Every parent with a live login, their email and linked children (with class), by name (read-only).</summary>
    Task<List<Parent>> ListWithChildrenAsync(CancellationToken ct = default);

    /// <summary>The profile of a login user (read-only); null when the user is not a parent.</summary>
    Task<Parent?> ForUserAsync(int userId, CancellationToken ct = default);

    /// <summary>The parent's child links (read-only).</summary>
    Task<List<ParentStudent>> LinksAsync(int parentId, CancellationToken ct = default);

    /// <summary>One child link, tracked; null when the child is not linked.</summary>
    Task<ParentStudent?> FindLinkAsync(int parentId, int studentId, CancellationToken ct = default);

    void AddLink(ParentStudent link);

    void RemoveLink(ParentStudent link);
}
