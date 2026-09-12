using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.GetByJournalId;

public record GetJournalItemsByJournalIdQuery(int JournalId) : IQuery<List<JournalItemDto>>;

public class GetJournalItemsByJournalIdQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalItemsByJournalIdQuery, List<JournalItemDto>>
{
    public async Task<List<JournalItemDto>> Handle(GetJournalItemsByJournalIdQuery request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.JournalId && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.JournalId}' was not found for the current user.");
        }

        var journalItems = await context.JournalItems
            .AsNoTracking()
            .Include(x => x.Tags)
            .Where(x => x.UserId == userContext.UserId && x.JournalId == request.JournalId)
            .OrderByDescending(x => x.CreatedOn)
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
