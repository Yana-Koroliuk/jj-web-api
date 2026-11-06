using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Get;

public record GetAiAnalysesQuery() : IQuery<List<AiAnalysisDto>>;

public class GetAiAnalysesQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : IQueryHandler<GetAiAnalysesQuery, List<AiAnalysisDto>>
{
    public async Task<List<AiAnalysisDto>> Handle(GetAiAnalysesQuery request, CancellationToken cancellationToken)
    {
        var aiAnalyses = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .OrderByDescending(x => x.CreatedOn)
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
            .ToListAsync(cancellationToken);

        return aiAnalyses;
    }
}
