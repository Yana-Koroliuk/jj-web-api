using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Journals.GetById;

public record GetJournalByIdQuery(int Id) : IQuery<JournalDto>;

public class GetJournalByIdQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalByIdQuery, JournalDto>
{
    public async Task<JournalDto> Handle(GetJournalByIdQuery request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals
            .AsNoTracking()
            .Include(x => x.JournalItems)
            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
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
            .SingleOrDefaultAsync(cancellationToken); ;

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        return journal;
    }
}
