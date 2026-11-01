using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Update;

public record UpdateAiPersonaCommand(
    int Id,
    string Name,
    string Description,
    string? Characteristics,
    string AvatarSource,
    string? VoiceProfile = null) : ICommand<int>;

public class UpdateAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<UpdateAiPersonaCommand, int>
{
    public async Task<int> Handle(UpdateAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found for the current user.");
        }

        aiPersona.Name = request.Name;
        aiPersona.Description = request.Description;
        aiPersona.Characteristics = request.Characteristics;
        aiPersona.VoiceProfile = request.VoiceProfile;
        aiPersona.AvatarSource = request.AvatarSource;
        aiPersona.Visibility = AiPersonaVisibility.Private;

        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
