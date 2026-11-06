using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.SetCompletion;

public record SetActionItemCompletionCommand(int Id, bool? IsCompleted) : ICommand<int>;

public class SetActionItemCompletionCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext) : ICommandHandler<SetActionItemCompletionCommand, int>
{
    public async Task<int> Handle(SetActionItemCompletionCommand request, CancellationToken cancellationToken)
    {
        var actionItem = await context.ActionItems
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (actionItem is null)
        {
            throw new NotFoundException($"ActionItem with ID '{request.Id}' was not found for the current user.");
        }

        var isCompleted = request.IsCompleted!.Value;
        actionItem.IsCompleted = isCompleted;
        await context.SaveChangesAsync(cancellationToken);

        return actionItem.Id;
    }
}
