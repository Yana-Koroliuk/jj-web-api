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
        var hasFavorite = await HasFavoriteAnalysisAsync(request.JournalItemId, cancellationToken);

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
        var shouldBeFavorite =
            generationOutcome.GenerationStatus == AiAnalysisGenerationStatus.Ready &&
            (request.IsFavorite || !hasFavorite);

        var aiAnalysis = new AiAnalysis
        {
            JournalItemId = request.JournalItemId,
            AiPersonaId = request.AiPersonaId,
            UserId = userContext.UserId,
            ResultJson = resultJson,
            Snapshot = journalItem.ContentPlain,
            IsFavorite = false,
        };

        context.AiAnalyses.Add(aiAnalysis);
        context.AiAnalysisQuotaUsages.Add(new AiAnalysisQuotaUsage
        {
            UserId = userContext.UserId
        });

        await context.SaveChangesAsync(cancellationToken);

        await RemoveStaleNonReadyAnalysesAsync(aiAnalysis.Id, request, cancellationToken);

        if (shouldBeFavorite)
        {
            await context.AiAnalyses
                .Where(x =>
                    x.JournalItemId == request.JournalItemId &&
                    x.UserId == userContext.UserId &&
                    (x.Id == aiAnalysis.Id || x.IsFavorite))
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.IsFavorite,
                        x => x.Id == aiAnalysis.Id),
                    cancellationToken);
        }

        return aiAnalysis.Id;
    }

    private async Task RemoveStaleNonReadyAnalysesAsync(
        int createdAnalysisId,
        CreateAiAnalysisCommand request,
        CancellationToken cancellationToken)
    {
        var relatedAnalyses = await context.AiAnalyses
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.JournalItemId == request.JournalItemId &&
                x.AiPersonaId == request.AiPersonaId)
            .Select(x => new
            {
                x.Id,
                x.ResultJson
            })
            .ToListAsync(cancellationToken);

        var nonReadyIdsToDelete = relatedAnalyses
            .Where(x => x.Id != createdAnalysisId && !IsReadyAnalysis(x.ResultJson))
            .Select(x => x.Id)
            .ToList();

        if (nonReadyIdsToDelete.Count == 0)
        {
            return;
        }

        await context.AiAnalyses
            .Where(x => nonReadyIdsToDelete.Contains(x.Id))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private bool IsReadyAnalysis(string resultJson)
    {
        var result = resultJsonSerializer.DeserializeOrFallback(resultJson);
        return result.Meta?.GenerationStatus == AiAnalysisGenerationStatus.Ready;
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

    private async Task<bool> HasFavoriteAnalysisAsync(int journalItemId, CancellationToken cancellationToken)
    {
        var favoriteResults = await context.AiAnalyses
            .AsNoTracking()
            .Where(x =>
                x.JournalItemId == journalItemId &&
                x.UserId == userContext.UserId &&
                x.IsFavorite)
            .Select(x => x.ResultJson)
            .ToListAsync(cancellationToken);

        return favoriteResults.Any(IsReadyAnalysis);
    }
}
