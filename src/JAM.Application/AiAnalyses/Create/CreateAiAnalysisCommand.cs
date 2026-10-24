using FluentValidation;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Create;

public record CreateAiAnalysisCommand(int JournalItemId, int AiPersonaId, bool IsFavorite) : ICommand<int>;

public class CreateAiAnalysisCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisGenerationService generationService,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : ICommandHandler<CreateAiAnalysisCommand, int>
{
    private const int PreviousEntriesLimit = 3;

    public async Task<int> Handle(CreateAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await GetJournalItemAsync(request.JournalItemId, cancellationToken);
        var aiPersona = await GetAiPersonaAsync(request.AiPersonaId, cancellationToken);
        var previousEntries = await GetPreviousEntriesAsync(journalItem, cancellationToken);

        var generationOutcome = await generationService.GenerateAsync(
            journalItem,
            previousEntries,
            aiPersona,
            cancellationToken);

        var analysisResult = generationOutcome.Result with
        {
            Meta = new AiAnalysisMetaDto(generationOutcome.GenerationStatus)
        };

        var resultJson = resultJsonSerializer.Serialize(analysisResult);

        var aiAnalysis = new AiAnalysis
        {
            JournalItemId = request.JournalItemId,
            AiPersonaId = request.AiPersonaId,
            UserId = userContext.UserId,
            ResultJson = resultJson,
            Snapshot = journalItem.ContentPlain,
            IsFavorite = request.IsFavorite,
        };

        context.AiAnalyses.Add(aiAnalysis);
        context.AiAnalysisQuotaUsages.Add(new AiAnalysisQuotaUsage
        {
            UserId = userContext.UserId
        });

        await context.SaveChangesAsync(cancellationToken);

        return aiAnalysis.Id;
    }

    private async Task<JournalItem> GetJournalItemAsync(int journalItemId, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == journalItemId && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{journalItemId}' is not found.");
        }

        if (string.IsNullOrWhiteSpace(journalItem.ContentPlain))
        {
            throw new ValidationException($"JournalItem with ID '{journalItemId}' has an empty content.");
        }

        return journalItem;
    }

    private async Task<AiPersona> GetAiPersonaAsync(int aiPersonaId, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == aiPersonaId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{aiPersonaId}' is not found.");
        }

        if (string.IsNullOrWhiteSpace(aiPersona.Name))
        {
            throw new ValidationException($"AiPersona with ID '{aiPersonaId}' has an empty name.");
        }

        if (string.IsNullOrWhiteSpace(aiPersona.Description))
        {
            throw new ValidationException($"AiPersona with ID '{aiPersonaId}' has an empty description.");
        }

        return aiPersona;
    }

    private async Task<List<JournalItem>> GetPreviousEntriesAsync(JournalItem journalItem, CancellationToken cancellationToken)
    {
        return await context.JournalItems
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && x.JournalId == journalItem.JournalId && x.Id != journalItem.Id)
            .OrderByDescending(x => x.CreatedOn)
            .Take(PreviousEntriesLimit)
            .ToListAsync(cancellationToken);
    }
}
