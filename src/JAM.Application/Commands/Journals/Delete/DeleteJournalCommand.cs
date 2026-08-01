using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.Journals.Delete;

public record DeleteJournalCommand(int Id) : IRequest;

public class DeleteJournalCommandHandler(IApplicationDbContext context, IUserContext userContext) : IRequestHandler<DeleteJournalCommand>
{
    public async Task Handle(DeleteJournalCommand request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        context.Journals.Remove(journal);
        await context.SaveChangesAsync(cancellationToken);
    }
}
