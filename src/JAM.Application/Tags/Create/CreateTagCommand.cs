using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Entities;

namespace JAM.Application.Tags.Create;

public record CreateTagCommand(string Name, string Color) : ICommand<int>;

public class CreateTagCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<CreateTagCommand, int>
{
    public async Task<int> Handle(CreateTagCommand request, CancellationToken cancellationToken)
    {
        var tag = new Tag
        {
            Name = request.Name,
            Color = request.Color,
            UserId = userContext.UserId
        };

        context.Tags.Add(tag);
        await context.SaveChangesAsync(cancellationToken);

        return tag.Id;
    }
}
