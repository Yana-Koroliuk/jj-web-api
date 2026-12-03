using System.Text;
using JAM.Application.Abstractions.Ai;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Data;
using JAM.Application.DTOs;
using JAM.Domain.JournalItems;
using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JAM.Application.AiAnalyses.Create.Rag;

internal sealed class AiAnalysisRagContextProvider(
    IApplicationDbContext context,
    AiAnalysisRagCorpusSynchronizer corpusSynchronizer,
    IAiAnalysisRagSearchClient searchClient,
    ITextEmbeddingService embeddingService,
    AiAnalysisInternalGuidanceProvider guidanceProvider,
    IOptions<RagOptions> ragOptions,
    ILogger<AiAnalysisRagContextProvider> logger)
{
    public async Task<AiAnalysisRagContext> GetContextAsync(JournalItem currentJournalItem, CancellationToken cancellationToken)
    {
        var options = ragOptions.Value;

        if (!options.Enabled)
        {
            logger.LogInformation("AI analysis RAG is disabled by configuration. Using fallback recent-context retrieval. journalItemId={JournalItemId}", currentJournalItem.Id);
            return await BuildFallbackContextAsync(currentJournalItem, retrievalMode: "recent-context", usedFallback: false, cancellationToken);
        }

        try
        {
            logger.LogInformation("Starting AI analysis RAG retrieval. journalItemId={JournalItemId}, userId={UserId}", currentJournalItem.Id, currentJournalItem.UserId);
            var snapshot = await corpusSynchronizer.SynchronizeAsync(currentJournalItem, cancellationToken);
            var queryEmbedding = await embeddingService.GenerateEmbeddingAsync(BuildQueryText(currentJournalItem), cancellationToken);

            var currentLimit = Math.Max(1, options.RetrievedJournalItemsLimit * options.CurrentJournalSharePercent / 100);
            var crossLimit = Math.Max(0, options.RetrievedJournalItemsLimit - currentLimit);

            var currentJournalResults = await searchClient.SearchAsync(new RagSearchRequest(
                    UserId: currentJournalItem.UserId,
                    Kind: RagDocumentKind.JournalItem,
                    QueryEmbedding: queryEmbedding,
                    QueryText: currentJournalItem.ContentPlain,
                    Top: currentLimit,
                    KNearestNeighbors: Math.Max(currentLimit * 4, 20),
                    JournalFilterMode: RagJournalFilterMode.IncludeJournal,
                    JournalId: currentJournalItem.JournalId,
                    ExcludedSourceId: currentJournalItem.Id),
                cancellationToken);

            var crossJournalResults = crossLimit == 0
                ? []
                : await searchClient.SearchAsync(new RagSearchRequest(
                        UserId: currentJournalItem.UserId,
                        Kind: RagDocumentKind.JournalItem,
                        QueryEmbedding: queryEmbedding,
                        QueryText: currentJournalItem.ContentPlain,
                        Top: crossLimit,
                        KNearestNeighbors: Math.Max(crossLimit * 4, 10),
                        JournalFilterMode: RagJournalFilterMode.ExcludeJournal,
                        JournalId: currentJournalItem.JournalId,
                        ExcludedSourceId: currentJournalItem.Id),
                    cancellationToken);

            var patternResults = options.RetrievedUserPatternsLimit == 0
                ? []
                : await searchClient.SearchAsync(new RagSearchRequest(
                        UserId: currentJournalItem.UserId,
                        Kind: RagDocumentKind.UserPattern,
                        QueryEmbedding: queryEmbedding,
                        QueryText: currentJournalItem.ContentPlain,
                        Top: options.RetrievedUserPatternsLimit,
                        KNearestNeighbors: Math.Max(options.RetrievedUserPatternsLimit * 4, 10)),
                    cancellationToken);

            var guidanceResults = options.RetrievedGuidanceLimit == 0
                ? []
                : await searchClient.SearchAsync(new RagSearchRequest(
                        UserId: Guid.Empty,
                        Kind: RagDocumentKind.InternalGuidance,
                        QueryEmbedding: queryEmbedding,
                        QueryText: currentJournalItem.ContentPlain,
                        Top: options.RetrievedGuidanceLimit,
                        KNearestNeighbors: Math.Max(options.RetrievedGuidanceLimit * 4, 10)),
                    cancellationToken);

            var currentJournalItems = MapJournalResults(currentJournalResults, snapshot, currentJournalItem.Id, currentJournalItem.JournalId, includeCurrentJournal: true, currentLimit);
            var crossJournalItems = MapJournalResults(crossJournalResults, snapshot, currentJournalItem.Id, currentJournalItem.JournalId, includeCurrentJournal: false, crossLimit);
            var userPatterns = MapPatternResults(patternResults, snapshot, options.RetrievedUserPatternsLimit);
            var guidance = MapGuidanceResults(guidanceResults, snapshot, options.RetrievedGuidanceLimit);

            logger.LogInformation(
                "Completed AI analysis RAG retrieval. journalItemId={JournalItemId}, currentItems={CurrentItems}, crossItems={CrossItems}, patterns={Patterns}, guidance={Guidance}",
                currentJournalItem.Id, currentJournalItems.Count, crossJournalItems.Count, userPatterns.Count, guidance.Count);

            if (currentJournalItems.Count == 0 && crossJournalItems.Count == 0)
            {
                logger.LogWarning("AI analysis RAG retrieval returned empty context. Falling back. journalItemId={JournalItemId}", currentJournalItem.Id);
                return await BuildFallbackContextAsync(currentJournalItem, retrievalMode: "rag-empty-fallback", usedFallback: true, cancellationToken);
            }

            return new AiAnalysisRagContext(
                currentJournalItems,
                crossJournalItems,
                userPatterns,
                guidance,
                RetrievalMode: "azure-ai-search-rag",
                UsedFallback: false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "AI analysis RAG retrieval failed with exception. journalItemId={JournalItemId}", currentJournalItem.Id);
            return await BuildFallbackContextAsync(currentJournalItem, retrievalMode: "rag-error-fallback", usedFallback: true, cancellationToken);
        }
    }

    private async Task<AiAnalysisRagContext> BuildFallbackContextAsync(
        JournalItem currentJournalItem,
        string retrievalMode,
        bool usedFallback,
        CancellationToken cancellationToken)
    {
        var options = ragOptions.Value;
        var currentLimit = Math.Max(1, options.RetrievedJournalItemsLimit * options.CurrentJournalSharePercent / 100);
        var crossLimit = Math.Max(0, options.RetrievedJournalItemsLimit - currentLimit);

        var currentJournalItems = await context.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .Where(x =>
                x.UserId == currentJournalItem.UserId &&
                x.JournalId == currentJournalItem.JournalId &&
                x.Id != currentJournalItem.Id &&
                !string.IsNullOrWhiteSpace(x.ContentPlain))
            .OrderByDescending(x => x.CreatedOn)
            .ThenByDescending(x => x.Id)
            .Take(currentLimit)
            .Select(x => new AiAnalysisRagJournalItem(
                x.Id,
                x.JournalId,
                x.CreatedOn,
                x.Mood,
                x.Tags.Select(tag => tag.Name).ToList(),
                x.ContentPlain,
                0))
            .ToListAsync(cancellationToken);

        var crossJournalItems = crossLimit == 0
            ? []
            : await context.JournalItems
                .AsNoTracking()
                .Include(x => x.Tags)
                .Where(x =>
                    x.UserId == currentJournalItem.UserId &&
                    x.JournalId != currentJournalItem.JournalId &&
                    !string.IsNullOrWhiteSpace(x.ContentPlain))
                .OrderByDescending(x => x.CreatedOn)
                .ThenByDescending(x => x.Id)
                .Take(crossLimit)
                .Select(x => new AiAnalysisRagJournalItem(
                    x.Id,
                    x.JournalId,
                    x.CreatedOn,
                    x.Mood,
                    x.Tags.Select(tag => tag.Name).ToList(),
                    x.ContentPlain,
                    0))
                .ToListAsync(cancellationToken);

        var userPatterns = await context.UserPatterns
            .AsNoTracking()
            .Where(x => x.UserId == currentJournalItem.UserId && x.Status == UserPatternStatus.Active)
            .OrderByDescending(x => x.LastSeenOn)
            .ThenByDescending(x => x.ConfidenceScore)
            .ThenByDescending(x => x.EvidenceCount)
            .ThenByDescending(x => x.Id)
            .Take(options.RetrievedUserPatternsLimit)
            .Select(x => new UserPatternDto(
                x.Id,
                x.Title,
                x.Summary,
                x.Category,
                x.Status,
                x.ConfidenceScore,
                x.EvidenceCount,
                x.LastSeenOn))
            .ToListAsync(cancellationToken);

        var guidance = guidanceProvider
            .GetDocuments()
            .Take(options.RetrievedGuidanceLimit)
            .Select(x => new AiAnalysisRagGuidance(x.SourceId, x.Title, x.Content, 0))
            .ToList();

        return new AiAnalysisRagContext(currentJournalItems, crossJournalItems, userPatterns, guidance, retrievalMode, usedFallback);
    }

    private static string BuildQueryText(JournalItem currentJournalItem)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Current journal entry");
        builder.AppendLine($"Date: {currentJournalItem.CreatedOn:yyyy-MM-dd}");
        builder.AppendLine($"Mood: {currentJournalItem.Mood?.ToString() ?? "unknown"}");
        builder.AppendLine("Content:");
        builder.Append(currentJournalItem.ContentPlain.Trim());
        return builder.ToString();
    }

    private static List<AiAnalysisRagJournalItem> MapJournalResults(
        IReadOnlyList<RagSearchResult> results,
        AiAnalysisRagCorpusSnapshot snapshot,
        int currentJournalItemId,
        int currentJournalId,
        bool includeCurrentJournal,
        int limit)
    {
        if (limit == 0)
        {
            return [];
        }

        var mapped = new List<AiAnalysisRagJournalItem>(limit);
        var seen = new HashSet<int>();

        foreach (var result in results)
        {
            if (!int.TryParse(result.SourceId, out var journalItemId) || journalItemId == currentJournalItemId)
            {
                continue;
            }

            if (!snapshot.JournalItemsById.TryGetValue(journalItemId, out var journalItem))
            {
                continue;
            }

            if (includeCurrentJournal && journalItem.JournalId != currentJournalId)
            {
                continue;
            }

            if (!includeCurrentJournal && journalItem.JournalId == currentJournalId)
            {
                continue;
            }

            if (!seen.Add(journalItem.Id))
            {
                continue;
            }

            mapped.Add(new AiAnalysisRagJournalItem(
                journalItem.Id,
                journalItem.JournalId,
                journalItem.CreatedOn,
                journalItem.Mood,
                journalItem.Tags.Select(x => x.Name).ToList(),
                journalItem.ContentPlain,
                result.Score));

            if (mapped.Count == limit)
            {
                break;
            }
        }

        return mapped;
    }

    private static List<UserPatternDto> MapPatternResults(
        IReadOnlyList<RagSearchResult> results,
        AiAnalysisRagCorpusSnapshot snapshot,
        int limit)
    {
        if (limit == 0)
        {
            return [];
        }

        var mapped = new List<UserPatternDto>(limit);
        var seen = new HashSet<int>();

        foreach (var result in results)
        {
            if (!int.TryParse(result.SourceId, out var patternId) ||
                !snapshot.UserPatternsById.TryGetValue(patternId, out var pattern) ||
                !seen.Add(patternId))
            {
                continue;
            }

            mapped.Add(pattern);

            if (mapped.Count == limit)
            {
                break;
            }
        }

        return mapped;
    }

    private static List<AiAnalysisRagGuidance> MapGuidanceResults(
        IReadOnlyList<RagSearchResult> results,
        AiAnalysisRagCorpusSnapshot snapshot,
        int limit)
    {
        if (limit == 0)
        {
            return [];
        }

        var mapped = new List<AiAnalysisRagGuidance>(limit);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var result in results)
        {
            if (!snapshot.GuidanceBySourceId.TryGetValue(result.SourceId, out var document) ||
                !seen.Add(result.SourceId))
            {
                continue;
            }

            mapped.Add(new AiAnalysisRagGuidance(document.SourceId, document.Title, document.Content, result.Score));

            if (mapped.Count == limit)
            {
                break;
            }
        }

        return mapped;
    }
}
