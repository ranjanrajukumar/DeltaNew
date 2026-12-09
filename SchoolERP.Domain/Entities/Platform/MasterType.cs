using SchoolERP.Domain.Common;

namespace SchoolERP.Domain.Entities;

/// <summary>
/// Table <c>master_types</c>: one master list (Relation, Religion, Application documents...). Its options are the
/// <see cref="MasterItem"/> rows that point at it. Built-in lists (<see cref="IsSystem"/>) are used by the forms by key and
/// cannot be deleted; a school can add lists of its own.
/// </summary>
public class MasterType : AuditableEntity
{
    public int Id { get; set; }
    /// <summary>The stable name the forms use, e.g. relation or application_document. Never changes once created.</summary>
    public string Key { get; set; } = null!;
    public string Label { get; set; } = null!;
    /// <summary>A document list: its options can be marked required (must be uploaded).</summary>
    public bool Documents { get; set; }
    /// <summary>Built in: the code depends on it, so it cannot be deleted.</summary>
    public bool IsSystem { get; set; }
    public int SortOrder { get; set; }

    public ICollection<MasterItem> Items { get; set; } = [];
}
