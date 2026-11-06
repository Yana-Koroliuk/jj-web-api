using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.Update;

public record UpdateActionItemCommand(int Id, string Content, bool IsCompleted) : ICommand<int>;

public class UpdateActionItemCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext) : ICommandHandler<UpdateActionItemCommand, int>
{
    public async Task<int> Handle(UpdateActionItemCommand request, CancellationToken cancellationToken)
    {
        var actionItem = await context.ActionItems
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (actionItem is null)
        {
            throw new NotFoundException($"ActionItem with ID '{request.Id}' was not found for the current user.");
        }

        actionItem.Content = request.Content;
        actionItem.IsCompleted = request.IsCompleted;
        await context.SaveChangesAsync(cancellationToken);

        return actionItem.Id;
    }
}
