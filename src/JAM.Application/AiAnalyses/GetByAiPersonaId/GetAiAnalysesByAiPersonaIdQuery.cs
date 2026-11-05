using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.GetByAiPersonaId;

public record GetAiAnalysesByAiPersonaIdQuery(int AiPersonaId) : IQuery<List<AiAnalysisDto>>;

public class GetAiAnalysesByAiPersonaIdQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : IQueryHandler<GetAiAnalysesByAiPersonaIdQuery, List<AiAnalysisDto>>
{
    public async Task<List<AiAnalysisDto>> Handle(GetAiAnalysesByAiPersonaIdQuery request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.AiPersonaId && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.AiPersonaId}' was not found for the current user.");
        }

        var aiAnalyses = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.AiPersonaId == request.AiPersonaId && x.UserId == userContext.UserId)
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
