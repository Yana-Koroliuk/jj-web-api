using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Entities;

namespace JAM.Application.AiPersonas.Create;

public record CreateAiPersonaCommand(string Name, string Description, string? Characteristics) : ICommand<int>;

public class CreateAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<CreateAiPersonaCommand, int>
{
    public async Task<int> Handle(CreateAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = new AiPersona
        {
            UserId = userContext.UserId,
            Name = request.Name,
            Description = request.Description,
            Characteristics = request.Characteristics
        };

        context.AiPersonas.Add(aiPersona);
        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
