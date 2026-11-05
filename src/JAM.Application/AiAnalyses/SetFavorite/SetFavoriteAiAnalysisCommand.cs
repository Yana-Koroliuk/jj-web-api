using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Domain.AiAnalyses;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.SetFavorite;

public record SetFavoriteAiAnalysisCommand(int Id) : ICommand<int>;

public class SetFavoriteAiAnalysisCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : ICommandHandler<SetFavoriteAiAnalysisCommand, int>
{
    public async Task<int> Handle(SetFavoriteAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var aiAnalysis = await context.AiAnalyses
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiAnalysis is null)
        {
            throw new NotFoundException($"AiAnalysis with ID '{request.Id}' was not found for the current user.");
        }

        if (aiAnalysis.ResultStatus != AiAnalysisResultStatus.Ready)
        {
            throw new BadRequestException($"AiAnalysis with ID '{request.Id}' is not ready and cannot be marked as favorite.");
        }

        try
        {
            resultJsonSerializer.Deserialize(aiAnalysis.ResultJson, aiAnalysis.Id);
        }
        catch (InvalidOperationException ex)
        {
            throw new BadRequestException($"AiAnalysis with ID '{request.Id}' has invalid result data and cannot be marked as favorite.", ex);
        }

        if (aiAnalysis.IsFavorite)
        {
            return aiAnalysis.Id;
        }

        await context.AiAnalyses
            .Where(x =>
                x.JournalItemId == aiAnalysis.JournalItemId &&
                x.UserId == userContext.UserId &&
                (x.Id == aiAnalysis.Id || x.IsFavorite))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.IsFavorite,
                    x => x.Id == aiAnalysis.Id),
                cancellationToken);

        return aiAnalysis.Id;
    }
}
