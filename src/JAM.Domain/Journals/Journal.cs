using JAM.Domain.Abstractions;
using JAM.Domain.JournalItems;

namespace JAM.Domain.Journals;

public class Journal : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Color { get; set; } = "#FFFFFF";
    public bool IsFavorite { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;

    public ICollection<JournalItem> JournalItems { get; set; } = [];
}
