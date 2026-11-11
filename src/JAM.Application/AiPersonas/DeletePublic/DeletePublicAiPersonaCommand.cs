using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.DeletePublic;

public record DeletePublicAiPersonaCommand(int Id) : ICommand;

public sealed class DeletePublicAiPersonaCommandHandler(IApplicationDbContext context)
    : ICommandHandler<DeletePublicAiPersonaCommand>
{
    public async Task Handle(DeletePublicAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(
            x => x.Id == request.Id &&
                x.Visibility == AiPersonaVisibility.Public &&
                x.UserId == Guid.Empty,
            cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"Public AiPersona with ID '{request.Id}' was not found.");
        }

        context.AiPersonas.Remove(aiPersona);
        await context.SaveChangesAsync(cancellationToken);
    }
}
