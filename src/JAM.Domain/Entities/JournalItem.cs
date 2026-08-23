using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class JournalItem : AuditableEntity
{
    public int Id { get; set; }
    public string Content { get; set; } = String.Empty;
    public int? Mood { get; set; }
    public Guid UserId { get; set; }
    public int JournalId { get; set; }
    public Journal Journal { get; set; } = null!;
    public ICollection<Tag> Tags { get; set; } = [];
}
