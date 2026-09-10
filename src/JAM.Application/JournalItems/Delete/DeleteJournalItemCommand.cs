using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.Delete;

public record DeleteJournalItemCommand(int Id) : ICommand;

public class DeleteJournalItemCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<DeleteJournalItemCommand>
{
    public async Task Handle(DeleteJournalItemCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{request.Id}' was not found for the current user.");
        }

        context.JournalItems.Remove(journalItem);
        await context.SaveChangesAsync(cancellationToken);
    }
}
