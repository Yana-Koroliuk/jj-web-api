using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Entities.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Journals.UpdateStatus;

public record UpdateJournalStatusCommand(int Id, EntityStatus Status) : ICommand<int>;

public class UpdateJournalStatusCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<UpdateJournalStatusCommand, int>
{
    public async Task<int> Handle(UpdateJournalStatusCommand request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        if (journal.Status == request.Status)
        {
            return journal.Id;
        }

        journal.Status = request.Status;

        await context.SaveChangesAsync(cancellationToken);

        return journal.Id;
    }
}
