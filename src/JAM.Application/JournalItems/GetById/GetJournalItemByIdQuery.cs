using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.GetById;

public record GetJournalItemByIdQuery(int Id) : IQuery<JournalItemDto>;

public class GetJournalItemByIdQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalItemByIdQuery, JournalItemDto>
{
    public async Task<JournalItemDto> Handle(GetJournalItemByIdQuery request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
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
            .SingleOrDefaultAsync(cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID {request.Id} not found.");
        }

        return journalItem;
    }
}
