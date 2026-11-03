using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.UpdateStatus;

public record UpdateActionItemStatusCommand(int Id, EntityStatus Status) : ICommand<int>;

public class UpdateActionItemStatusCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext) : ICommandHandler<UpdateActionItemStatusCommand, int>
{
    public async Task<int> Handle(UpdateActionItemStatusCommand request, CancellationToken cancellationToken)
    {
        var actionItem = await context.ActionItems
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (actionItem is null)
        {
            throw new NotFoundException($"ActionItem with ID '{request.Id}' was not found for the current user.");
        }

        if (actionItem.Status == request.Status)
        {
            return actionItem.Id;
        }

        actionItem.Status = request.Status;
        await context.SaveChangesAsync(cancellationToken);

        return actionItem.Id;
    }
}
