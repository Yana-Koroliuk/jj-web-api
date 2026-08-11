using AutoMapper;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.Tags.Update;

public record UpdateTagCommand(int Id, string Name) : IRequest<int>;

public class UpdateTagCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<UpdateTagCommand, int>
{
    public async Task<int> Handle(UpdateTagCommand request, CancellationToken cancellationToken)
    {
        var tag = await context.Tags.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (tag is null)
        {
            throw new NotFoundException($"Tag with ID '{request.Id}' was not found for the current user.");
        }

        mapper.Map(request, tag);

        await context.SaveChangesAsync(cancellationToken);

        return tag.Id;
    }
}
