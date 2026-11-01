using JAM.Application.Abstractions.Data;
using JAM.Application.DTOs;
using JAM.Domain.AiAnalyses;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Create.Analyses;

internal sealed class AiAnalysisWriter(IApplicationDbContext context, IAiAnalysisResultJsonSerializer resultJsonSerializer)
{
    public async Task<int> CreateAsync(int journalItemId, int aiPersonaId, Guid userId, string snapshot, AiAnalysisGeneration generation, CancellationToken cancellationToken)
    {
        var analysisResult = generation.Result with
        {
            Meta = new AiAnalysisMetaDto(generation.Status)
        };

        var shouldPromoteToFavorite = generation.Status == AiAnalysisGenerationStatus.Ready;
        var relatedAnalyses = await context.AiAnalyses
            .Where(x =>
                x.UserId == userId &&
                x.JournalItemId == journalItemId &&
                x.AiPersonaId == aiPersonaId)
            .ToListAsync(cancellationToken);

        var nonReadyAnalysesToDelete = relatedAnalyses
            .Where(x => resultJsonSerializer.DeserializeOrFallback(x.ResultJson).Meta?.GenerationStatus != AiAnalysisGenerationStatus.Ready)
            .ToList();

        if (shouldPromoteToFavorite)
        {
            var currentFavorites = await context.AiAnalyses
                .Where(x =>
                    x.JournalItemId == journalItemId &&
                    x.UserId == userId &&
                    x.IsFavorite)
                .ToListAsync(cancellationToken);

            foreach (var currentFavorite in currentFavorites)
            {
                currentFavorite.IsFavorite = false;
            }
        }

        var analysis = new AiAnalysis
        {
            JournalItemId = journalItemId,
            AiPersonaId = aiPersonaId,
            UserId = userId,
            ResultJson = resultJsonSerializer.Serialize(analysisResult),
            Snapshot = snapshot,
            IsFavorite = shouldPromoteToFavorite
        };

        context.AiAnalyses.Add(analysis);
        context.AiAnalysisQuotaUsages.Add(new AiAnalysisQuotaUsage
        {
            UserId = userId
        });

        if (nonReadyAnalysesToDelete.Count > 0)
        {
            context.AiAnalyses.RemoveRange(nonReadyAnalysesToDelete);
        }

        await context.SaveChangesAsync(cancellationToken);

        return analysis.Id;
    }
}
