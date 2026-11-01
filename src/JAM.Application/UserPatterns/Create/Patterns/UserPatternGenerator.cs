using JAM.Domain.JournalItems;
using JAM.Domain.UserPatterns;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace JAM.Application.UserPatterns.Create.Patterns;

internal sealed record UserPatternCandidate(string Title, string Summary, string? Category, int ConfidenceScore, List<UserPatternCandidateEvidence> Evidence);

internal sealed record UserPatternCandidateEvidence(int JournalItemId, string Excerpt, UserPatternSignalType SignalType, int Strength);

internal sealed class UserPatternGenerator(
    IChatClient aiChatClient,
    IUserPatternCandidateJsonSerializer candidateJsonSerializer,
    IUserPatternCandidateValidator candidateValidator,
    ILogger<UserPatternGenerator> logger)
{
    private static readonly TimeSpan ExtractionTimeout = TimeSpan.FromSeconds(1.5);

    public async Task<IReadOnlyList<UserPatternCandidate>> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        JournalItem currentJournalItem,
        IReadOnlyList<JournalItem> recentJournalItems,
        CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, systemPrompt),
            new(ChatRole.User, userPrompt)
        };

        try
        {
            using var extractionTimeoutTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            extractionTimeoutTokenSource.CancelAfter(ExtractionTimeout);

            var rawResponse = await GetRawResponseAsync(
                messages,
                new ChatOptions
                {
                    MaxOutputTokens = 400
                },
                extractionTimeoutTokenSource.Token);

            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                logger.LogWarning("User pattern generation rejected. code={Code} journalItemId={JournalItemId}", "pattern_parse_failed", currentJournalItem.Id);
                return [];
            }

            if (!candidateJsonSerializer.TryDeserialize(rawResponse, out var patternCandidates) || patternCandidates is null)
            {
                logger.LogWarning("User pattern generation rejected. code={Code} journalItemId={JournalItemId}", "pattern_parse_failed", currentJournalItem.Id);
                return [];
            }

            if (patternCandidates.Count > 2)
            {
                logger.LogWarning("User pattern generation rejected. code={Code} journalItemId={JournalItemId}", "pattern_too_many_candidates", currentJournalItem.Id);
                return [];
            }

            var journalItemsById = recentJournalItems
                .Append(currentJournalItem)
                .GroupBy(x => x.Id)
                .ToDictionary(x => x.Key, x => x.First());

            var acceptedCandidates = new List<UserPatternCandidate>();

            foreach (var candidate in patternCandidates)
            {
                if (candidateValidator.TryValidate(candidate, journalItemsById, out var sanitizedCandidate, out var rejectionCode))
                {
                    acceptedCandidates.Add(sanitizedCandidate);
                    continue;
                }

                logger.LogWarning("User pattern generation dropped candidate. code={Code} journalItemId={JournalItemId} candidateTitle={CandidateTitle}", rejectionCode, currentJournalItem.Id, candidate.Title);
            }

            logger.LogInformation("User pattern generation completed. journalItemId={JournalItemId} acceptedCandidates={AcceptedCandidates}", currentJournalItem.Id, acceptedCandidates.Count);

            return acceptedCandidates;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("User pattern generation skipped after timeout. code={Code} journalItemId={JournalItemId} timeoutSeconds={TimeoutSeconds}", "pattern_timeout", currentJournalItem.Id, ExtractionTimeout.TotalSeconds);
            return [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "User pattern generation failed. code={Code} journalItemId={JournalItemId}", "pattern_provider_exception", currentJournalItem.Id);
            return [];
        }
    }

    private async Task<string> GetRawResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        var segments = new List<string>();

        await foreach (var update in aiChatClient.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            if (!string.IsNullOrWhiteSpace(update.Text))
            {
                segments.Add(update.Text);
            }
        }

        return string.Concat(segments).Trim();
    }
}
