using AutoMapper;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.AiPersonas.Update;

public record UpdateAiPersonaCommand(int Id, string Name, string Description, string? Characteristics) : IRequest<int>;

public class UpdateAiPersonaCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<UpdateAiPersonaCommand, int>
{
    public async Task<int> Handle(UpdateAiPersonaCommand request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found for the current user.");
        }

        mapper.Map(request, aiPersona);

        await context.SaveChangesAsync(cancellationToken);

        return aiPersona.Id;
    }
}
