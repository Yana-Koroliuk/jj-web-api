using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class Journal : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#FFFFFF";

    public ICollection<JournalItem> JournalItems { get; set; } = [];
}
