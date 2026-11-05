using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.GetById;

public record GetAiAnalysisByIdQuery(int Id) : IQuery<AiAnalysisDto>;

public class GetAiAnalysisByIdQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : IQueryHandler<GetAiAnalysisByIdQuery, AiAnalysisDto>
{
    public async Task<AiAnalysisDto> Handle(GetAiAnalysisByIdQuery request, CancellationToken cancellationToken)
    {
        var aiAnalysis = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
            .Select(x => new AiAnalysisDto(
                x.Id,
                x.JournalItemId,
                x.AiPersonaId,
                resultJsonSerializer.Deserialize(x.ResultJson, x.Id),
                x.ResultStatus.ToString(),
                x.Snapshot,
                x.IsFavorite,
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy))
            .SingleOrDefaultAsync(cancellationToken);

        if (aiAnalysis is null)
        {
            throw new NotFoundException($"AiAnalysis with ID '{request.Id}' was not found for the current user.");
        }

        return aiAnalysis;
    }
}
