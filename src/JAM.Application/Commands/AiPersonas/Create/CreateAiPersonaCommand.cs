using AutoMapper;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;

namespace JAM.Application.Commands.AiPersonas.Create;

public record CreateAiPersonaCommand(string Name, string Description, string? Characteristics) : IRequest<int>;

public class CreateAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<CreateAiPersonaCommand, int>
{
    public async Task<int> Handle(CreateAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = mapper.Map<AiPersona>(request);

        aiPersona.UserId = userContext.UserId;

        context.AiPersonas.Add(aiPersona);
        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
