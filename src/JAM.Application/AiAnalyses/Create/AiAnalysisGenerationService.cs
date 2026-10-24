using FluentValidation;
using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace JAM.Application.AiAnalyses.Create;

public interface IAiAnalysisGenerationService
{
    Task<AiAnalysisGenerationResult> GenerateAsync(
        JournalItem journalItem,
        IReadOnlyCollection<JournalItem> previousEntries,
        AiPersona aiPersona,
        CancellationToken cancellationToken);
}

public readonly record struct AiAnalysisGenerationResult(
    AiAnalysisResultDto Result,
    AiAnalysisGenerationStatus GenerationStatus);

public sealed class AiAnalysisGenerationService(
    IChatClient aiChatClient,
    IAiAnalysisPromptBuilder promptBuilder,
    IValidator<AiAnalysisResultDto> resultValidator,
    IAiAnalysisFallbackFactory fallbackFactory,
    IAiAnalysisResultJsonSerializer resultJsonSerializer,
    ILogger<AiAnalysisGenerationService> logger) : IAiAnalysisGenerationService
{
    private const int RetryMaxOutputTokens = 800;
    private const int MinConcreteTokenLength = 3;
    private const int MinConcreteTokenOverlap = 3;
    private static readonly Regex TokenSplitRegex = new(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public async Task<AiAnalysisGenerationResult> GenerateAsync(
        JournalItem journalItem,
        IReadOnlyCollection<JournalItem> previousEntries,
        AiPersona aiPersona,
        CancellationToken cancellationToken)
    {
        var systemPrompt = promptBuilder.BuildSystemPrompt();
        var userPrompt = promptBuilder.BuildUserPrompt(journalItem, previousEntries, aiPersona);

        return await GenerateAnalysisResultAsync(systemPrompt, userPrompt, aiPersona, journalItem, cancellationToken);
    }

    private async Task<AiAnalysisGenerationResult> GenerateAnalysisResultAsync(
        string systemPrompt,
        string userPrompt,
        AiPersona aiPersona,
        JournalItem journalItem,
        CancellationToken cancellationToken)
    {
        var initialMessages = new List<ChatMessage>
        {
            new(ChatRole.System, systemPrompt),
            new(ChatRole.User, userPrompt)
        };

        try
        {
            var firstRawResponse = await GetRawResponseAsync(initialMessages, options: null, cancellationToken);

            if (TryBuildAnalysisResult(firstRawResponse, journalItem.ContentPlain, out var firstResult, out var firstFailureReason))
            {
                return new AiAnalysisGenerationResult(firstResult, AiAnalysisGenerationStatus.Ready);
            }

            logger.LogWarning(
                "AI analysis generation first pass failed. reason={Reason} personaId={AiPersonaId} journalItemId={JournalItemId}",
                firstFailureReason,
                aiPersona.Id,
                journalItem.Id);

            var repairPrompt = promptBuilder.BuildRepairPrompt(firstRawResponse);
            var retryMessages = new List<ChatMessage>(initialMessages)
            {
                new(ChatRole.Assistant, firstRawResponse),
                new(ChatRole.User, repairPrompt)
            };

            var retryOptions = new ChatOptions
            {
                MaxOutputTokens = RetryMaxOutputTokens
            };

            var secondRawResponse = await GetRawResponseAsync(retryMessages, retryOptions, cancellationToken);

            if (TryBuildAnalysisResult(secondRawResponse, journalItem.ContentPlain, out var secondResult, out var secondFailureReason))
            {
                return new AiAnalysisGenerationResult(secondResult, AiAnalysisGenerationStatus.Ready);
            }

            logger.LogWarning(
                "AI analysis generation fallback used after retry failure. reason={Reason} personaId={AiPersonaId} journalItemId={JournalItemId}",
                secondFailureReason,
                aiPersona.Id,
                journalItem.Id);

            var fallbackResult = fallbackFactory.Create();
            return new AiAnalysisGenerationResult(
                fallbackResult,
                AiAnalysisGenerationStatus.Limited);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                ex,
                "AI analysis generation provider exception. personaId={AiPersonaId} journalItemId={JournalItemId}",
                aiPersona.Id,
                journalItem.Id);

            logger.LogWarning(
                "AI analysis generation fallback used. personaId={AiPersonaId} journalItemId={JournalItemId}",
                aiPersona.Id,
                journalItem.Id);

            var fallbackResult = fallbackFactory.Create();
            return new AiAnalysisGenerationResult(
                fallbackResult,
                AiAnalysisGenerationStatus.Limited);
        }
    }

    private bool TryBuildAnalysisResult(
        string rawResponse,
        string journalEntryContent,
        out AiAnalysisResultDto result,
        out string failureReason)
    {
        result = default!;
        failureReason = string.Empty;

        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            failureReason = "empty_response";
            return false;
        }

        if (!resultJsonSerializer.TryDeserialize(rawResponse, out var deserialized) || deserialized is null)
        {
            failureReason = "parse_failed";
            return false;
        }

        var validation = resultValidator.Validate(deserialized);
        if (!validation.IsValid)
        {
            failureReason = BuildValidationFailureReason(validation);
            return false;
        }

        if (!HasAnchoredEvidence(deserialized, journalEntryContent))
        {
            failureReason = "validation_failed:evidence_not_anchored";
            return false;
        }

        result = deserialized;
        return true;
    }

    private static bool HasAnchoredEvidence(AiAnalysisResultDto result, string journalEntryContent)
    {
        var normalizedEntry = NormalizeForComparison(journalEntryContent);
        if (string.IsNullOrWhiteSpace(normalizedEntry))
        {
            return false;
        }

        var entryTokens = ExtractConcreteTokens(normalizedEntry);
        if (entryTokens.Count == 0)
        {
            return false;
        }

        foreach (var evidence in result.Insights.Select(x => x.EvidenceFromText))
        {
            if (string.IsNullOrWhiteSpace(evidence))
            {
                continue;
            }

            var normalizedEvidence = NormalizeForComparison(evidence);
            if (string.IsNullOrWhiteSpace(normalizedEvidence))
            {
                continue;
            }

            if (normalizedEntry.Contains(normalizedEvidence, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var evidenceTokens = ExtractConcreteTokens(normalizedEvidence);
            var overlapCount = evidenceTokens.Count(entryTokens.Contains);
            if (overlapCount >= MinConcreteTokenOverlap)
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> ExtractConcreteTokens(string value)
    {
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var token in TokenSplitRegex.Split(value))
        {
            if (token.Length >= MinConcreteTokenLength)
            {
                tokens.Add(token);
            }
        }

        return tokens;
    }

    private static string NormalizeForComparison(string value)
    {
        var normalizedWhitespace = WhitespaceRegex.Replace(value.ReplaceLineEndings(" "), " ");
        return normalizedWhitespace.Trim();
    }

    private async Task<string> GetRawResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        CancellationToken cancellationToken)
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

    private static string BuildValidationFailureReason(FluentValidation.Results.ValidationResult validationResult)
    {
        var errorCode = validationResult.Errors
            .Select(x => x.ErrorCode)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        return string.IsNullOrWhiteSpace(errorCode)
            ? "validation_failed"
            : $"validation_failed:{errorCode}";
    }
}
