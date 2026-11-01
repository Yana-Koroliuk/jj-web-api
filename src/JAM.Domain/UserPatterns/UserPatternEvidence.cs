using JAM.Domain.Abstractions;
using JAM.Domain.JournalItems;

namespace JAM.Domain.UserPatterns;

public class UserPatternEvidence : AuditableEntity
{
    public int Id { get; set; }
    public int UserPatternId { get; set; }
    public int? JournalItemId { get; set; }
    public string Excerpt { get; set; } = string.Empty;
    public UserPatternSignalType SignalType { get; set; } = UserPatternSignalType.ExactExcerpt;
    public int Strength { get; set; }

    public UserPattern UserPattern { get; set; } = null!;
    public JournalItem? JournalItem { get; set; }
}
