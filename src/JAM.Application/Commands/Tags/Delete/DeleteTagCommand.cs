using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.Tags.Delete;

public record DeleteTagCommand(int Id) : IRequest;

public class DeleteTagCommandHandler(IApplicationDbContext context, IUserContext userContext) : IRequestHandler<DeleteTagCommand>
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
