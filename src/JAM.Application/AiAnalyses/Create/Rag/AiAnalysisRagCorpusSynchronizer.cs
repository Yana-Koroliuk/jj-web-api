using System.Security.Cryptography;
using System.Text;
using JAM.Application.Abstractions.Ai;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Data;
using JAM.Application.DTOs;
using JAM.Domain.JournalItems;
using JAM.Domain.Rag;
using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JAM.Application.AiAnalyses.Create.Rag;

internal sealed class AiAnalysisRagCorpusSynchronizer(
    IApplicationDbContext context,
    IAiAnalysisRagSearchClient searchClient,
    ITextEmbeddingService embeddingService,
    AiAnalysisInternalGuidanceProvider guidanceProvider,
    IOptions<RagOptions> ragOptions,
    IOptions<OpenAiOptions> openAiOptions)
{
    private static readonly Guid SystemGuid = Guid.Empty;

    public async Task<AiAnalysisRagCorpusSnapshot> SynchronizeAsync(JournalItem currentJournalItem, CancellationToken cancellationToken)
    {
        await searchClient.EnsureIndexAsync(cancellationToken);

        var journalItems = await GetCandidateJournalItemsAsync(currentJournalItem, cancellationToken);
        var userPatterns = await GetCandidateUserPatternsAsync(currentJournalItem.UserId, cancellationToken);
        var guidance = guidanceProvider.GetDocuments();

        var sourceDocuments = new List<RagSourceDocument>();
        sourceDocuments.AddRange(journalItems.Select(ToJournalItemSourceDocument));
        sourceDocuments.AddRange(userPatterns.Select(pattern => ToUserPatternSourceDocument(currentJournalItem.UserId, pattern)));
        sourceDocuments.AddRange(guidance.Select(ToGuidanceSourceDocument));

        await UpsertChangedDocumentsAsync(sourceDocuments, cancellationToken);

        return new AiAnalysisRagCorpusSnapshot(
            journalItems.ToDictionary(x => x.Id),
            userPatterns.ToDictionary(x => x.Id),
            guidance.ToDictionary(x => x.SourceId, StringComparer.Ordinal));
    }

    private async Task<IReadOnlyList<JournalItem>> GetCandidateJournalItemsAsync(JournalItem currentJournalItem, CancellationToken cancellationToken)
    {
        var options = ragOptions.Value;
        var totalLimit = Math.Max(1, options.MaxJournalItemsToIndexPerAnalysis);
        var currentJournalLimit = Math.Clamp(totalLimit * options.CurrentJournalSharePercent / 100, 1, totalLimit);
        var crossJournalLimit = Math.Max(0, totalLimit - currentJournalLimit);

        var currentJournalItems = await context.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .Where(x =>
                x.UserId == currentJournalItem.UserId &&
                x.JournalId == currentJournalItem.JournalId &&
                !string.IsNullOrWhiteSpace(x.ContentPlain))
            .OrderByDescending(x => x.CreatedOn)
            .ThenByDescending(x => x.Id)
            .Take(currentJournalLimit)
            .ToListAsync(cancellationToken);

        var crossJournalItems = crossJournalLimit == 0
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
                .Take(crossJournalLimit)
                .ToListAsync(cancellationToken);

        if (currentJournalItems.All(x => x.Id != currentJournalItem.Id))
        {
            currentJournalItems.Add(currentJournalItem);
        }

        return currentJournalItems
            .Concat(crossJournalItems)
            .GroupBy(x => x.Id)
            .Select(x => x.First())
            .ToList();
    }

    private async Task<IReadOnlyList<UserPatternDto>> GetCandidateUserPatternsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await context.UserPatterns
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == UserPatternStatus.Active)
            .OrderByDescending(x => x.LastSeenOn)
            .ThenByDescending(x => x.ConfidenceScore)
            .ThenByDescending(x => x.EvidenceCount)
            .ThenByDescending(x => x.Id)
            .Take(Math.Max(20, ragOptions.Value.RetrievedUserPatternsLimit * 5))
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
    }

    private async Task UpsertChangedDocumentsAsync(IReadOnlyList<RagSourceDocument> sourceDocuments, CancellationToken cancellationToken)
    {
        if (sourceDocuments.Count == 0)
        {
            return;
        }

        var keys = sourceDocuments.Select(x => x.DocumentKey).ToList();
        var states = await context.RagDocumentIndexStates
            .Where(x => keys.Contains(x.DocumentKey))
            .ToListAsync(cancellationToken);

        var statesByKey = states.ToDictionary(x => x.DocumentKey, StringComparer.Ordinal);
        var searchDocuments = new List<RagSearchDocument>();
        var changedSources = new List<RagSourceDocument>();
        var openAi = openAiOptions.Value;

        foreach (var source in sourceDocuments)
        {
            var contentHash = BuildContentHash(source);

            if (statesByKey.TryGetValue(source.DocumentKey, out var existingState) &&
                existingState.ContentHash == contentHash &&
                existingState.EmbeddingModelName == openAi.EmbeddingModelName &&
                existingState.EmbeddingDimensions == openAi.EmbeddingDimensions)
            {
                continue;
            }

            var embedding = await embeddingService.GenerateEmbeddingAsync(source.EmbeddingText, cancellationToken);
            searchDocuments.Add(new RagSearchDocument(
                source.DocumentKey,
                source.UserId,
                source.Kind,
                source.SourceId,
                source.JournalId,
                source.Title,
                source.Content,
                source.CreatedOn,
                source.Tags,
                embedding));
            changedSources.Add(source with { ContentHash = contentHash });
        }

        if (searchDocuments.Count == 0)
        {
            return;
        }

        await searchClient.UpsertDocumentsAsync(searchDocuments, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var source in changedSources)
        {
            if (!statesByKey.TryGetValue(source.DocumentKey, out var state))
            {
                state = new RagDocumentIndexState
                {
                    UserId = source.UserId,
                    DocumentKey = source.DocumentKey,
                    SourceKind = source.Kind.ToString(),
                    SourceId = source.SourceId
                };

                context.RagDocumentIndexStates.Add(state);
                statesByKey[source.DocumentKey] = state;
            }

            state.ContentHash = source.ContentHash;
            state.EmbeddingModelName = openAi.EmbeddingModelName;
            state.EmbeddingDimensions = openAi.EmbeddingDimensions;
            state.LastIndexedOn = now;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static RagSourceDocument ToJournalItemSourceDocument(JournalItem journalItem)
    {
        var tags = journalItem.Tags
            .Select(x => x.Name)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var title = $"Journal item {journalItem.Id}";
        var content = journalItem.ContentPlain.Trim();
        var embeddingText = new StringBuilder()
            .AppendLine("Journal entry")
            .AppendLine($"Date: {journalItem.CreatedOn:yyyy-MM-dd}")
            .AppendLine($"Mood: {FormatMood(journalItem.Mood)}")
            .AppendLine($"Tags: {(tags.Count == 0 ? "none" : string.Join(", ", tags))}")
            .AppendLine("Content:")
            .Append(content)
            .ToString();

        return new RagSourceDocument(
            DocumentKey: BuildDocumentKey(RagDocumentKind.JournalItem, journalItem.UserId, journalItem.Id.ToString()),
            UserId: journalItem.UserId,
            Kind: RagDocumentKind.JournalItem,
            SourceId: journalItem.Id.ToString(),
            JournalId: journalItem.JournalId,
            Title: title,
            Content: content,
            CreatedOn: journalItem.CreatedOn,
            Tags: tags,
            EmbeddingText: embeddingText);
    }

    private static RagSourceDocument ToUserPatternSourceDocument(Guid userId, UserPatternDto pattern)
    {
        var title = pattern.Title.Trim();
        var content = pattern.Summary.Trim();
        var embeddingText = new StringBuilder()
            .AppendLine("User pattern")
            .AppendLine($"Title: {title}")
            .AppendLine($"Category: {(string.IsNullOrWhiteSpace(pattern.Category) ? "none" : pattern.Category.Trim())}")
            .AppendLine($"Confidence: {pattern.ConfidenceScore}")
            .AppendLine($"Evidence count: {pattern.EvidenceCount}")
            .AppendLine("Summary:")
            .Append(content)
            .ToString();

        return new RagSourceDocument(
            DocumentKey: BuildDocumentKey(RagDocumentKind.UserPattern, userId, pattern.Id.ToString()),
            UserId: userId,
            Kind: RagDocumentKind.UserPattern,
            SourceId: pattern.Id.ToString(),
            JournalId: null,
            Title: title,
            Content: content,
            CreatedOn: pattern.LastSeenOn,
            Tags: [],
            EmbeddingText: embeddingText);
    }

    private static RagSourceDocument ToGuidanceSourceDocument(AiAnalysisInternalGuidanceDocument document)
    {
        return new RagSourceDocument(
            DocumentKey: BuildDocumentKey(RagDocumentKind.InternalGuidance, SystemGuid, document.SourceId),
            UserId: SystemGuid,
            Kind: RagDocumentKind.InternalGuidance,
            SourceId: document.SourceId,
            JournalId: null,
            Title: document.Title,
            Content: document.Content,
            CreatedOn: DateTimeOffset.UnixEpoch,
            Tags: [],
            EmbeddingText: $"Internal analysis guidance\nTitle: {document.Title}\n{document.Content}");
    }

    private static string BuildDocumentKey(RagDocumentKind kind, Guid userId, string sourceId)
    {
        var raw = $"{kind}:{userId:D}:{sourceId}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string BuildContentHash(RagSourceDocument source)
    {
        var payload = $"{source.Kind}|{source.UserId:D}|{source.SourceId}|{source.JournalId}|{source.Title}|{source.Content}|{source.CreatedOn:O}|{string.Join(',', source.Tags)}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }

    private static string FormatMood(int? mood)
    {
        return mood switch
        {
            0 => "Low",
            1 => "Sad",
            2 => "Neutral",
            3 => "Good",
            4 => "Great",
            5 => "Amazing",
            _ => "Unknown"
        };
    }

    private sealed record RagSourceDocument(
        string DocumentKey,
        Guid UserId,
        RagDocumentKind Kind,
        string SourceId,
        int? JournalId,
        string Title,
        string Content,
        DateTimeOffset CreatedOn,
        IReadOnlyList<string> Tags,
        string EmbeddingText)
    {
        public string ContentHash { get; init; } = string.Empty;
    }
}

internal sealed record AiAnalysisRagCorpusSnapshot(
    IReadOnlyDictionary<int, JournalItem> JournalItemsById,
    IReadOnlyDictionary<int, UserPatternDto> UserPatternsById,
    IReadOnlyDictionary<string, AiAnalysisInternalGuidanceDocument> GuidanceBySourceId);
