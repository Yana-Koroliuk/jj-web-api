using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.JournalItems;

public record GetByIdJournalItemQuery(int Id) : IRequest<JournalItemDto>;

public class GetByIdJournalItemQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetByIdJournalItemQuery, JournalItemDto>
{
    public async Task<JournalItemDto> Handle(GetByIdJournalItemQuery request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken)
            ?? throw new NotFoundException($"JournalItem with ID {request.Id} not found.");

        return mapper.Map<JournalItemDto>(journalItem);
    }
}
