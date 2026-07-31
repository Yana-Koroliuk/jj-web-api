using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.Journals.GetById;

public record GetJournalByIdQuery(int Id) : IRequest<JournalDto>;

public class GetJournalByIdQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetJournalByIdQuery, JournalDto>
{
    public async Task<JournalDto> Handle(GetJournalByIdQuery request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        return mapper.Map<JournalDto>(journal);
    }
}
