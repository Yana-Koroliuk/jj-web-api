using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class Tag : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; private set; } = default!;
    public string Color { get; set; } = "#FFFFFF";

    public ICollection<JournalItem> JournalItems { get; set; } = [];
}
