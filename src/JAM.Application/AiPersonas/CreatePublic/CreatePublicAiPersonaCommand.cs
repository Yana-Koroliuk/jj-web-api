using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.CreatePublic;

public record CreatePublicAiPersonaCommand(
    string Name,
    string Description,
    string? Characteristics,
    string AvatarSource,
    string Type,
    string? VoiceProfile = null,
    int AdoptionCount = 0) : ICommand<int>;

public sealed class CreatePublicAiPersonaCommandHandler(IApplicationDbContext context)
    : ICommandHandler<CreatePublicAiPersonaCommand, int>
{
    public async Task<int> Handle(CreatePublicAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = new AiPersona
        {
            UserId = Guid.Empty,
            Name = request.Name,
            Description = request.Description,
            Characteristics = request.Characteristics,
            VoiceProfile = request.VoiceProfile,
            AvatarSource = request.AvatarSource,
            AdoptionCount = request.AdoptionCount,
            Type = Enum.Parse<AiPersonaType>(request.Type, ignoreCase: true),
            Visibility = AiPersonaVisibility.Public,
            Status = EntityStatus.Active,
            CreatedBy = "system",
        };

        context.AiPersonas.Add(aiPersona);
        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
