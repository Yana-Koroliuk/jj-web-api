using FluentValidation;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Create;

public record CreateAiAnalysisCommand(int JournalItemId, int AiPersonaId) : ICommand<int>;

internal sealed class CreateAiAnalysisCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    AiAnalysisContextProvider analysisContextProvider,
    AiAnalysisPromptBuilder promptBuilder,
    AiAnalysisGenerator analysisGenerator,
    AiAnalysisWriter analysisWriter) : ICommandHandler<CreateAiAnalysisCommand, int>
{
    public async Task<int> Handle(CreateAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == request.JournalItemId && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{request.JournalItemId}' is not found.");
        }

        if (string.IsNullOrWhiteSpace(journalItem.ContentPlain))
        {
            throw new ValidationException($"JournalItem with ID '{request.JournalItemId}' has an empty content.");
        }

        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.AiPersonaId && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.AiPersonaId}' is not found.");
        }

        if (aiPersona.Status != EntityStatus.Active)
        {
            throw new BadRequestException("Only active personas can be used for analysis.");
        }

        if (string.IsNullOrWhiteSpace(aiPersona.Name))
        {
            throw new ValidationException($"AiPersona with ID '{request.AiPersonaId}' has an empty name.");
        }

        if (string.IsNullOrWhiteSpace(aiPersona.Description))
        {
            throw new ValidationException($"AiPersona with ID '{request.AiPersonaId}' has an empty description.");
        }

        var recentJournalItems = await analysisContextProvider.GetRecentJournalItemsAsync(journalItem, cancellationToken);
        var relevantUserPatterns = await analysisContextProvider.GetRelevantUserPatternsAsync(userContext.UserId, cancellationToken);
        
        var systemPrompt = promptBuilder.BuildSystemPrompt();
        
        var userPrompt = promptBuilder.BuildUserPrompt(journalItem, aiPersona, recentJournalItems, relevantUserPatterns);

        var analysisResult = await analysisGenerator.GenerateAsync(systemPrompt, userPrompt, aiPersona, journalItem, cancellationToken);

        return await analysisWriter.CreateAsync(request.JournalItemId, request.AiPersonaId, userContext.UserId, journalItem.ContentPlain, analysisResult, cancellationToken);
    }
}
