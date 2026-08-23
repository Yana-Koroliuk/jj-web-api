using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class Tag : AuditableEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public ICollection<JournalItem> JournalItems { get; set; } = [];
}
