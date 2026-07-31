using AutoMapper;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.Journals.Update;

public record UpdateJournalCommand(int Id, string Name) : IRequest<int>;

public class UpdateJournalCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<UpdateJournalCommand, int>
{
    public async Task<int> Handle(UpdateJournalCommand request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        mapper.Map(request, journal);

        await context.SaveChangesAsync(cancellationToken);

        return journal.Id;
    }
}
