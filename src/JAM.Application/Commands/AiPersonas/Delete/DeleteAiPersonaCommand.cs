using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.AiPersonas.Delete;

public record DeleteAiPersonaCommand(int Id) : IRequest;

public class DeleteAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext) : IRequestHandler<DeleteAiPersonaCommand>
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
