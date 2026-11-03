using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.GetById;

public record GetActionItemByIdQuery(int Id) : IQuery<ActionItemDto>;

public class GetActionItemByIdQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext) : IQueryHandler<GetActionItemByIdQuery, ActionItemDto>
{
    public async Task<ActionItemDto> Handle(GetActionItemByIdQuery request, CancellationToken cancellationToken)
    {
        var actionItem = await context.ActionItems
            .AsNoTracking()
            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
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
            .FirstOrDefaultAsync(cancellationToken);

        if (actionItem is null)
        {
            throw new NotFoundException($"ActionItem with ID '{request.Id}' was not found for the current user.");
        }

        return actionItem;
    }
}
