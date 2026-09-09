using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Tags.Delete;

public record DeleteTagCommand(int Id) : ICommand;

public class DeleteTagCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<DeleteTagCommand>
{
    public async Task Handle(DeleteTagCommand request, CancellationToken cancellationToken)
    {
        var tag = await context.Tags.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (tag is null)
        {
            throw new NotFoundException($"Tag with ID '{request.Id}' was not found for the current user.");
        }

        context.Tags.Remove(tag);
        await context.SaveChangesAsync(cancellationToken);
    }
}
