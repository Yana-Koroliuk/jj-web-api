using JAM.Application.AiAnalyses.Create;
using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal sealed record AiAnalysisGeneration(AiAnalysisResultDto Result, AiAnalysisResultStatus ResultStatus);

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
                return new AiAnalysisGeneration(firstResult, AiAnalysisResultStatus.Ready);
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
                return new AiAnalysisGeneration(secondResult, AiAnalysisResultStatus.Ready);
            }

            logger.LogWarning("AI analysis generation fallback used after retry failure. reason={Reason} personaId={AiPersonaId} journalItemId={JournalItemId}", secondFailureReason, aiPersona.Id, currentJournalItem.Id);

            return new AiAnalysisGeneration(CreateFallbackResult(), AiAnalysisResultStatus.Fallback);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "AI analysis generation provider exception. personaId={AiPersonaId} journalItemId={JournalItemId}", aiPersona.Id, currentJournalItem.Id);

            logger.LogWarning("AI analysis generation fallback used. personaId={AiPersonaId} journalItemId={JournalItemId}", aiPersona.Id, currentJournalItem.Id);

            return new AiAnalysisGeneration(CreateFallbackResult(), AiAnalysisResultStatus.Fallback);
        }
    }

    private async Task<string> GetRawResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options, CancellationToken cancellationToken)
    {
        var response = await aiChatClient.GetResponseAsync(messages, options, cancellationToken);
        return response.Text?.Trim() ?? string.Empty;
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
            Mood: AiAnalysisMood.Neutral);
    }
}
