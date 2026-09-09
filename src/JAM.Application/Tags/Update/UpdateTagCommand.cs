using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Tags.Update;

public record UpdateTagCommand(int Id, string Name, string Color) : ICommand<int>;

public class UpdateTagCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<UpdateTagCommand, int>
{
    public async Task<int> Handle(UpdateTagCommand request, CancellationToken cancellationToken)
    {
        var tag = await context.Tags.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (tag is null)
        {
            throw new NotFoundException($"Tag with ID '{request.Id}' was not found for the current user.");
        }

        tag.Name = request.Name;
        tag.Color = request.Color;

        await context.SaveChangesAsync(cancellationToken);

        return tag.Id;
    }
}
