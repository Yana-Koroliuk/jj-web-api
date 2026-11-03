using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.Delete;

public record DeleteActionItemCommand(int Id) : ICommand;

public class DeleteActionItemCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext) : ICommandHandler<DeleteActionItemCommand>
{
    public async Task Handle(DeleteActionItemCommand request, CancellationToken cancellationToken)
    {
        var actionItem = await context.ActionItems
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (actionItem is null)
        {
            throw new NotFoundException($"ActionItem with ID '{request.Id}' was not found for the current user.");
        }

        context.ActionItems.Remove(actionItem);
        await context.SaveChangesAsync(cancellationToken);
    }
}
