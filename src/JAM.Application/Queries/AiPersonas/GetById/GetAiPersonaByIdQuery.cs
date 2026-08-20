using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.AiPersonas.GetById;

public record GetAiPersonaByIdQuery(int Id) : IRequest<AiPersonaDto>;

public class GetAiPersonaByIdQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAiPersonaByIdQuery, AiPersonaDto>
{
    public async Task<AiPersonaDto> Handle(GetAiPersonaByIdQuery request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found for the current user.");
        }

        return mapper.Map<AiPersonaDto>(aiPersona);
    }
}
