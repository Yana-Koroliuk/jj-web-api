using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Adopt;

public record AdoptAiPersonaCommand(int Id) : ICommand<int>;

public class AdoptAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<AdoptAiPersonaCommand, int>
{
    public async Task<int> Handle(AdoptAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersonaSource = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (aiPersonaSource is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found.");
        }

        if (aiPersonaSource.Status != EntityStatus.Active || aiPersonaSource.Visibility != AiPersonaVisibility.Public)
        {
            throw new BadRequestException("Only active, public mentors can be adopted.");
        }

        if (aiPersonaSource.UserId == userContext.UserId)
        {
            throw new BadRequestException("You cannot adopt your own mentor.");
        }

        var aiPersonaClone = new AiPersona
        {
            UserId = userContext.UserId,
            Name = aiPersonaSource.Name,
            Description = aiPersonaSource.Description,
            Characteristics = aiPersonaSource.Characteristics,
            VoiceProfile = aiPersonaSource.VoiceProfile,
            AvatarSource = aiPersonaSource.AvatarSource,
            Type = aiPersonaSource.Type,
            Visibility = AiPersonaVisibility.Private,
        };

        context.AiPersonas.Add(aiPersonaClone);

        aiPersonaSource.AdoptionCount++;

        await context.SaveChangesAsync(cancellationToken);

        return aiPersonaClone.Id;
    }
}
