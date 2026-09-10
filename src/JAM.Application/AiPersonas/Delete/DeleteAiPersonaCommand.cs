using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Delete;

public record DeleteAiPersonaCommand(int Id) : ICommand;

public class DeleteAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<DeleteAiPersonaCommand>
{
    public async Task Handle(DeleteAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found for the current user.");
        }

        context.AiPersonas.Remove(aiPersona);
        await context.SaveChangesAsync(cancellationToken);
    }
}
