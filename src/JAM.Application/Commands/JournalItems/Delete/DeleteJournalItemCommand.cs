using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.JournalItems.Delete;

public record DeleteJournalItemCommand(int Id) : IRequest;

public class DeleteJournalItemCommandHandler(IApplicationDbContext context, IUserContext userContext) : IRequestHandler<DeleteJournalItemCommand>
{
    public async Task Handle(DeleteJournalItemCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken)
            ?? throw new NotFoundException($"JournalItem with ID '{request.Id}' was not found for the current user.");

        context.JournalItems.Remove(journalItem);
        await context.SaveChangesAsync(cancellationToken);
    }
}
