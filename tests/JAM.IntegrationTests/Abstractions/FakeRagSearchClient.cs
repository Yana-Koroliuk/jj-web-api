using System.Text.RegularExpressions;
using JAM.Application.Abstractions.Ai;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeRagSearchClientState
{
    private readonly Dictionary<string, RagSearchDocument> _documents = new(StringComparer.Ordinal);

    public IReadOnlyCollection<RagSearchDocument> Documents => _documents.Values.ToList();

    public void Upsert(IEnumerable<RagSearchDocument> documents)
    {
        foreach (var document in documents)
        {
            _documents[document.Id] = document;
        }
    }

    public void Reset() => _documents.Clear();
}

internal sealed class FakeRagSearchClient(FakeRagSearchClientState state) : IAiAnalysisRagSearchClient
{
    public Task EnsureIndexAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task UpsertDocumentsAsync(IReadOnlyCollection<RagSearchDocument> documents, CancellationToken cancellationToken)
    {
        state.Upsert(documents);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<RagSearchResult>> SearchAsync(RagSearchRequest request, CancellationToken cancellationToken)
    {
        var queryTokens = Tokenize(request.QueryText);
        var results = state.Documents
            .Where(document => document.UserId == request.UserId && document.Kind == request.Kind)
            .Where(document => MatchesJournalFilter(document, request))
            .Where(document => request.ExcludedSourceId is null || document.SourceId != request.ExcludedSourceId.Value.ToString())
            .Select(document => ToResult(document, Score(document, queryTokens)))
            .OrderByDescending(result => result.Score)
            .ThenByDescending(result => result.CreatedOn)
            .Take(request.Top)
            .ToList();

        return Task.FromResult<IReadOnlyList<RagSearchResult>>(results);
    }

    private static bool MatchesJournalFilter(RagSearchDocument document, RagSearchRequest request)
    {
        return request.JournalFilterMode switch
        {
            RagJournalFilterMode.IncludeJournal => document.JournalId == request.JournalId,
            RagJournalFilterMode.ExcludeJournal => document.JournalId != request.JournalId,
            _ => true
        };
    }

    private static RagSearchResult ToResult(RagSearchDocument document, double score)
    {
        return new RagSearchResult(
            document.Id,
            document.Kind,
            document.SourceId,
            document.JournalId,
            document.Title,
            document.Content,
            document.CreatedOn,
            document.Tags,
            score);
    }

    private static double Score(RagSearchDocument document, HashSet<string> queryTokens)
    {
        var documentTokens = Tokenize($"{document.Title} {document.Content} {string.Join(' ', document.Tags)}");
        var overlap = documentTokens.Count(queryTokens.Contains);
        return overlap + (document.Kind == RagDocumentKind.InternalGuidance ? 0.1 : 0);
    }

    private static HashSet<string> Tokenize(string value)
    {
        return Regex
            .Split(value.ToLowerInvariant(), @"\W+")
            .Where(token => token.Length >= 3)
            .ToHashSet(StringComparer.Ordinal);
    }
}
