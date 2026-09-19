using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Entities.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.UpdateStatus;

public record UpdateAiPersonaStatusCommand(int Id, EntityStatus Status) : ICommand<int>;

public class UpdateAiPersonaStatusCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<UpdateAiPersonaStatusCommand, int>
{
    public async Task<int> Handle(UpdateAiPersonaStatusCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found for the current user.");
        }

        if (aiPersona.Status == request.Status)
        {
            return aiPersona.Id;
        }

        aiPersona.Status = request.Status;

        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
