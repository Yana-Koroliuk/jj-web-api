namespace JAM.Application.DTOs;

public record ActionItemDto(
    int Id,
    int JournalItemId,
    string Content,
    bool IsCompleted,
    int AiAnalysisId,
    int RecommendationIndex);
