namespace JAM.Application.DTOs;

public record ActionItemDto(
    int Id,
    int JournalItemId,
    string Content,
    bool IsCompleted,
    string Status,
    int AiAnalysisId,
    int RecommendationIndex,
    int JournalId,
    string JournalName);
