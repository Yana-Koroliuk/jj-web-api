using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.UpdatePublic;

public record UpdatePublicAiPersonaCommand(
    int Id,
    string Name,
    string Description,
    string? Characteristics,
    string AvatarSource,
    string Type,
    string? VoiceProfile = null,
    int AdoptionCount = 0) : ICommand<int>;

public sealed class UpdatePublicAiPersonaCommandHandler(IApplicationDbContext context)
    : ICommandHandler<UpdatePublicAiPersonaCommand, int>
{
    public async Task<int> Handle(UpdatePublicAiPersonaCommand request, CancellationToken cancellationToken)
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

        aiPersona.Name = request.Name;
        aiPersona.Description = request.Description;
        aiPersona.Characteristics = request.Characteristics;
        aiPersona.VoiceProfile = request.VoiceProfile;
        aiPersona.AvatarSource = request.AvatarSource;
        aiPersona.AdoptionCount = request.AdoptionCount;
        aiPersona.Type = Enum.Parse<AiPersonaType>(request.Type, ignoreCase: true);
        aiPersona.Visibility = AiPersonaVisibility.Public;

        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
