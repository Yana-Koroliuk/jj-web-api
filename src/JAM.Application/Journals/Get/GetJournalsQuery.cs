using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Journals.Get;

public record GetJournalsQuery() : IQuery<List<JournalDto>>;

public class GetJournalsQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalsQuery, List<JournalDto>>
{
    public async Task<List<JournalDto>> Handle(GetJournalsQuery request, CancellationToken cancellationToken)
    {
        var journals = await context.Journals
            .AsNoTracking()
            .Include(x => x.JournalItems)
            .Where(x => x.UserId == userContext.UserId)
            .Select(x => new JournalDto(
                x.Id,
                x.Name,
                x.Color,
                x.JournalItems.Select(ji => ji.Id).ToList(),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return journals;
    }
}
