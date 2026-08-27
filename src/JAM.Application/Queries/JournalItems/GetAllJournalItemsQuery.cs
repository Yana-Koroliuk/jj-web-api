using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.JournalItems;

public record GetAllJournalItemsQuery() : IRequest<List<JournalItemDto>>;

public class GetAllJournalItemsQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAllJournalItemsQuery, List<JournalItemDto>>
{
    public async Task<List<JournalItemDto>> Handle(GetAllJournalItemsQuery request, CancellationToken cancellationToken)
    {
        var journalItems = await context.JournalItems.AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .Include(x => x.Tags)
            .ToListAsync(cancellationToken);

        return mapper.Map<List<JournalItemDto>>(journalItems);
    }
}
