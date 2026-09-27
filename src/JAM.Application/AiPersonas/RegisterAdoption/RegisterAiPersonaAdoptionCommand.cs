using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.RegisterAdoption;

public record RegisterAiPersonaAdoptionCommand(int Id) : ICommand<int>;

public class RegisterAiPersonaAdoptionCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<RegisterAiPersonaAdoptionCommand, int>
{
    public async Task<int> Handle(RegisterAiPersonaAdoptionCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found.");
        }

        if (aiPersona.Status != EntityStatus.Active || aiPersona.Visibility != AiPersonaVisibility.Public)
        {
            throw new BadRequestException("Only active, public mentors can be registered for adoption.");
        }

        if (aiPersona.UserId == userContext.UserId)
        {
            throw new BadRequestException("You cannot register adoption for your own mentor.");
        }

        aiPersona.AdoptionCount++;

        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
