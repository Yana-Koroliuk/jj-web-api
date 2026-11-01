using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Delete;

public record DeleteAiAnalysisCommand(int Id) : ICommand;

public class DeleteAiAnalysisCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : ICommandHandler<DeleteAiAnalysisCommand>
{
    public async Task Handle(DeleteAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var aiAnalysis = await context.AiAnalyses.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiAnalysis is null)
        {
            throw new NotFoundException($"AiAnalysis with ID '{request.Id}' was not found for the current user.");
        }

        var journalItemId = aiAnalysis.JournalItemId;
        var wasFavorite = aiAnalysis.IsFavorite;

        context.AiAnalyses.Remove(aiAnalysis);
        await context.SaveChangesAsync(cancellationToken);

        if (!wasFavorite)
        {
            return;
        }

        var remainingAnalyses = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == journalItemId && x.UserId == userContext.UserId)
            .OrderByDescending(x => x.CreatedOn)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.ResultJson
            })
            .ToListAsync(cancellationToken);

        var fallbackAnalysisId = remainingAnalyses
            .FirstOrDefault(x =>
                resultJsonSerializer.DeserializeOrFallback(x.ResultJson).Meta?.GenerationStatus == AiAnalysisGenerationStatus.Ready)
            ?.Id;

        if (!fallbackAnalysisId.HasValue)
        {
            return;
        }

        await context.AiAnalyses
            .Where(x =>
                x.JournalItemId == journalItemId &&
                x.UserId == userContext.UserId &&
                (x.Id == fallbackAnalysisId.Value || x.IsFavorite))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.IsFavorite,
                    x => x.Id == fallbackAnalysisId.Value),
                cancellationToken);
    }
}
