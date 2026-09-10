using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Journals.Delete;

public record DeleteJournalCommand(int Id) : ICommand;

public class DeleteJournalCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<DeleteJournalCommand>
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
