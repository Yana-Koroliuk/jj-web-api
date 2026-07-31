using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.Journals.GetAll;

public record GetAllJournalsQuery() : IRequest<List<JournalDto>>;

public class GetAllJournalsQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAllJournalsQuery, List<JournalDto>>
{
    public async Task<List<JournalDto>> Handle(GetAllJournalsQuery request, CancellationToken cancellationToken)
    {
        var journals = await context.Journals.AsNoTracking().Where(x => x.UserId == userContext.UserId).ToListAsync(cancellationToken);

        return mapper.Map<List<JournalDto>>(journals);
    }
}
