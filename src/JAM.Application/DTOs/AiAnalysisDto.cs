namespace JAM.Application.DTOs;

public record AiAnalysisDto(
    int Id,
    int JournalItemId,
    int AiPersonaId,
    string Insights,
    string Snapshot,
    bool IsFavorite,
    DateTimeOffset CreatedOn,
    string CreatedBy,
    DateTimeOffset? ModifiedOn,
    string? ModifiedBy);
