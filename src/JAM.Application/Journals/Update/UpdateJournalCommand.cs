using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Journals.Update;

public record UpdateJournalCommand(int Id, string Name, string? Description, string Color, bool IsFavorite) : ICommand<int>;

public class UpdateJournalCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<UpdateJournalCommand, int>
{
    public async Task<int> Handle(UpdateJournalCommand request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        journal.Name = request.Name;
        journal.Description = request.Description;
        journal.Color = request.Color;
        journal.IsFavorite = request.IsFavorite;

        await context.SaveChangesAsync(cancellationToken);

        return journal.Id;
    }
}
