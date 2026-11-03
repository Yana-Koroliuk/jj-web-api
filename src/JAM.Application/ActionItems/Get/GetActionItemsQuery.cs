using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.Get;

public record GetActionItemsQuery(bool? IsCompleted, int? JournalItemId) : IQuery<List<ActionItemDto>>;

public class GetActionItemsQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext) : IQueryHandler<GetActionItemsQuery, List<ActionItemDto>>
{
    public async Task<List<ActionItemDto>> Handle(GetActionItemsQuery request, CancellationToken cancellationToken)
    {
        var query = context.ActionItems
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId);

        if (request.IsCompleted.HasValue)
        {
            query = query.Where(x => x.IsCompleted == request.IsCompleted.Value);
        }

        if (request.JournalItemId.HasValue)
        {
            query = query.Where(x => x.JournalItemId == request.JournalItemId.Value);
        }

        return await query
            .OrderByDescending(x => x.CreatedOn)
            .Select(x => new ActionItemDto(
                x.Id,
                x.JournalItemId,
                x.Content,
                x.IsCompleted,
                x.Status.ToString(),
                x.AiAnalysisId,
                x.RecommendationIndex,
                x.JournalItem.JournalId,
                x.JournalItem.Journal.Name))
            .ToListAsync(cancellationToken);
    }
}
