using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Delete;

public record DeleteAiAnalysisCommand(int Id) : ICommand;

public class DeleteAiAnalysisCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<DeleteAiAnalysisCommand>
{
    public async Task Handle(DeleteAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var aiAnalysis = await context.AiAnalyses.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiAnalysis is null)
        {
            throw new NotFoundException($"AiAnalysis with ID '{request.Id}' was not found for the current user.");
        }

        context.AiAnalyses.Remove(aiAnalysis);
        await context.SaveChangesAsync(cancellationToken);
    }
}
