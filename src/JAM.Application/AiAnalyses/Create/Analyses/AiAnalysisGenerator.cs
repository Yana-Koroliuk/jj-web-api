using JAM.Application.AiAnalyses.Create;
using JAM.Application.DTOs;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal sealed record AiAnalysisGeneration(AiAnalysisResultDto Result, AiAnalysisGenerationStatus Status);

internal sealed class AiAnalysisGenerator(
    IChatClient aiChatClient,
    AiAnalysisPromptBuilder promptBuilder,
    IAiAnalysisResultValidator resultValidator,
    ILogger<AiAnalysisGenerator> logger)
{
    public async Task<AiAnalysisGeneration> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        AiPersona aiPersona,
        JournalItem currentJournalItem,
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

            if (resultValidator.TryValidate(firstRawResponse, currentJournalItem.ContentPlain, out var firstResult, out var firstFailureReason))
            {
                return new AiAnalysisGeneration(firstResult, AiAnalysisGenerationStatus.Ready);
            }

            logger.LogWarning("AI analysis generation first pass failed. reason={Reason} personaId={AiPersonaId} journalItemId={JournalItemId}", firstFailureReason, aiPersona.Id, currentJournalItem.Id);

            var repairPrompt = promptBuilder.BuildRepairPrompt(firstRawResponse);
            var retryMessages = new List<ChatMessage>(initialMessages)
            {
                new(ChatRole.Assistant, firstRawResponse),
                new(ChatRole.User, repairPrompt)
            };

            var retryOptions = new ChatOptions
            {
                MaxOutputTokens = 800
            };

            var secondRawResponse = await GetRawResponseAsync(retryMessages, retryOptions, cancellationToken);

            if (resultValidator.TryValidate(secondRawResponse, currentJournalItem.ContentPlain, out var secondResult, out var secondFailureReason))
            {
                return new AiAnalysisGeneration(secondResult, AiAnalysisGenerationStatus.Ready);
            }

            logger.LogWarning("AI analysis generation fallback used after retry failure. reason={Reason} personaId={AiPersonaId} journalItemId={JournalItemId}", secondFailureReason, aiPersona.Id, currentJournalItem.Id);

            return new AiAnalysisGeneration(CreateFallbackResult(), AiAnalysisGenerationStatus.Limited);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "AI analysis generation provider exception. personaId={AiPersonaId} journalItemId={JournalItemId}", aiPersona.Id, currentJournalItem.Id);

            logger.LogWarning("AI analysis generation fallback used. personaId={AiPersonaId} journalItemId={JournalItemId}", aiPersona.Id, currentJournalItem.Id);

            return new AiAnalysisGeneration(CreateFallbackResult(), AiAnalysisGenerationStatus.Limited);
        }
    }

    private async Task<string> GetRawResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options, CancellationToken cancellationToken)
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

    private static AiAnalysisResultDto CreateFallbackResult()
    {
        return new AiAnalysisResultDto(
            Opening: string.Empty,
            Summary: string.Empty,
            Insights: [],
            Recommendations: [],
            Closing: string.Empty,
            Quote: null,
            Mood: AiAnalysisMood.Neutral,
            Meta: new AiAnalysisMetaDto(AiAnalysisGenerationStatus.Limited));
    }
}
