using JAM.Application.DTOs;

namespace JAM.Application.AiAnalyses.Create.Rag;

internal sealed record AiAnalysisRagContext(
    IReadOnlyList<AiAnalysisRagJournalItem> CurrentJournalItems,
    IReadOnlyList<AiAnalysisRagJournalItem> CrossJournalItems,
    IReadOnlyList<UserPatternDto> UserPatterns,
    IReadOnlyList<AiAnalysisRagGuidance> Guidance,
    string RetrievalMode,
    bool UsedFallback);

internal sealed record AiAnalysisRagJournalItem(
    int Id,
    int JournalId,
    DateTimeOffset CreatedOn,
    int? Mood,
    IReadOnlyList<string> Tags,
    string ContentPlain,
    double Score);

internal sealed record AiAnalysisRagGuidance(
    string SourceId,
    string Title,
    string Content,
    double Score);

internal sealed record AiAnalysisInternalGuidanceDocument(
    string SourceId,
    string Title,
    string Content);
