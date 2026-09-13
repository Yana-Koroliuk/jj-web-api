using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.Get;

public record GetJournalItemsQuery() : IQuery<List<JournalItemDto>>;

public class GetJournalItemsQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalItemsQuery, List<JournalItemDto>>
{
    public async Task<List<JournalItemDto>> Handle(GetJournalItemsQuery request, CancellationToken cancellationToken)
    {
        var journalItems = await context.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .Where(x => x.UserId == userContext.UserId)
            .Select(x => new JournalItemDto(
                x.Id,
                x.JournalId,
                x.ContentPlain,
                x.ContentJson,
                x.Mood,
                x.Tags
                .Select(t => new TagDto(
                    t.Id,
                    t.Name,
                    t.Color,
                    t.JournalItems
                    .Select(ji => ji.Id)
                    .ToList(),
                    t.CreatedOn,
                    t.CreatedBy,
                    t.ModifiedOn,
                    t.ModifiedBy
                    ))
                .ToList(),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return journalItems;
    }
}
