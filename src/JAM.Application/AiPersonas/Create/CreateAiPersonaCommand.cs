using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.Create;

public record CreateAiPersonaCommand(
    string Name,
    string Description,
    string? Characteristics,
    string AvatarSource,
    string Type,
    string? VoiceProfile = null) : ICommand<int>;

public class CreateAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<CreateAiPersonaCommand, int>
{
    public async Task<int> Handle(CreateAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = new AiPersona
        {
            UserId = userContext.UserId,
            Name = request.Name,
            Description = request.Description,
            Characteristics = request.Characteristics,
            VoiceProfile = request.VoiceProfile,
            AvatarSource = request.AvatarSource,
            Type = Enum.Parse<AiPersonaType>(request.Type, ignoreCase: true),
            Visibility = AiPersonaVisibility.Private,
        };

        context.AiPersonas.Add(aiPersona);
        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
