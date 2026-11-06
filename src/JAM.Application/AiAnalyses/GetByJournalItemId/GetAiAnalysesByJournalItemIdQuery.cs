using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.GetByJournalItemId;

public record GetAiAnalysesByJournalItemIdQuery(int JournalItemId) : IQuery<List<AiAnalysisDto>>;

public class GetAiAnalysesByJournalItemIdQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer) : IQueryHandler<GetAiAnalysesByJournalItemIdQuery, List<AiAnalysisDto>>
{
    public async Task<List<AiAnalysisDto>> Handle(GetAiAnalysesByJournalItemIdQuery request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.JournalItemId && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{request.JournalItemId}' was not found for the current user.");
        }

        var aiAnalyses = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.JournalItemId == request.JournalItemId && x.UserId == userContext.UserId)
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
