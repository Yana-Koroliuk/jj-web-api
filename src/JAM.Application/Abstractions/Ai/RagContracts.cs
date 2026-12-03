namespace JAM.Application.Abstractions.Ai;

public enum RagDocumentKind
{
    JournalItem,
    UserPattern,
    InternalGuidance
}

public enum RagJournalFilterMode
{
    Any,
    IncludeJournal,
    ExcludeJournal
}

public sealed record RagSearchDocument(
    string Id,
    Guid UserId,
    RagDocumentKind Kind,
    string SourceId,
    int? JournalId,
    string Title,
    string Content,
    DateTimeOffset CreatedOn,
    IReadOnlyList<string> Tags,
    IReadOnlyList<float> ContentVector);

public sealed record RagSearchRequest(
    Guid UserId,
    RagDocumentKind Kind,
    IReadOnlyList<float> QueryEmbedding,
    string QueryText,
    int Top,
    int KNearestNeighbors,
    RagJournalFilterMode JournalFilterMode = RagJournalFilterMode.Any,
    int? JournalId = null,
    int? ExcludedSourceId = null);

public sealed record RagSearchResult(
    string Id,
    RagDocumentKind Kind,
    string SourceId,
    int? JournalId,
    string Title,
    string Content,
    DateTimeOffset CreatedOn,
    IReadOnlyList<string> Tags,
    double Score);

public interface ITextEmbeddingService
{
    Task<IReadOnlyList<float>> GenerateEmbeddingAsync(string input, CancellationToken cancellationToken);
}

public interface IAiAnalysisRagSearchClient
{
    Task EnsureIndexAsync(CancellationToken cancellationToken);

    Task UpsertDocumentsAsync(IReadOnlyCollection<RagSearchDocument> documents, CancellationToken cancellationToken);

    Task<IReadOnlyList<RagSearchResult>> SearchAsync(RagSearchRequest request, CancellationToken cancellationToken);
}
