using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.AiAnalyses.Delete;

public record DeleteAiAnalysisCommand(int Id) : IRequest;

public class DeleteAiAnalysisCommandHandler(IApplicationDbContext context, IUserContext userContext) : IRequestHandler<DeleteAiAnalysisCommand>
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
