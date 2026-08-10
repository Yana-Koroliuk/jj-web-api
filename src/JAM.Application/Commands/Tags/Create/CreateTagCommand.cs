using AutoMapper;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;

namespace JAM.Application.Commands.Tags.Create;

public record CreateTagCommand(string Name) : IRequest<int>;

public class CreateTagCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<CreateTagCommand, int>
{
    public async Task<int> Handle(CreateTagCommand request, CancellationToken cancellationToken)
    {
        var tag = mapper.Map<Tag>(request);

        tag.UserId = userContext.UserId;

        context.Tags.Add(tag);
        await context.SaveChangesAsync(cancellationToken);

        return tag.Id;
    }
}
