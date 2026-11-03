using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.GetByJournalItemId;

public record GetActionItemsByJournalItemIdQuery(int JournalItemId) : IQuery<List<ActionItemDto>>;

public class GetActionItemsByJournalItemIdQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext) : IQueryHandler<GetActionItemsByJournalItemIdQuery, List<ActionItemDto>>
{
    public async Task<List<ActionItemDto>> Handle(GetActionItemsByJournalItemIdQuery request, CancellationToken cancellationToken)
    {
        var journalItemExists = await context.JournalItems
            .AsNoTracking()
            .AnyAsync(x => x.Id == request.JournalItemId && x.UserId == userContext.UserId, cancellationToken);

        if (!journalItemExists)
        {
            throw new NotFoundException($"JournalItem with ID '{request.JournalItemId}' was not found for the current user.");
        }

        return await context.ActionItems
            .AsNoTracking()
            .Where(x => x.JournalItemId == request.JournalItemId && x.UserId == userContext.UserId)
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
