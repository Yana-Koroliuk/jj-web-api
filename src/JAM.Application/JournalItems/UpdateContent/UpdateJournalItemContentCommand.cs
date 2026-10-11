using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.UpdateContent;

public record UpdateJournalItemContentCommand(int Id, string ContentPlain, string ContentJson) : ICommand<int>;

public class UpdateJournalItemContentCommandHandler(IApplicationDbContext context, IUserContext userContext)
    : ICommandHandler<UpdateJournalItemContentCommand, int>
{
    public async Task<int> Handle(UpdateJournalItemContentCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        journalItem.ContentPlain = request.ContentPlain;
        journalItem.ContentJson = request.ContentJson;

        await context.SaveChangesAsync(cancellationToken);

        return journalItem.Id;
    }
}
