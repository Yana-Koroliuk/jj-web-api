using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.AiPersonas.GetAll;

public record GetAllAiPersonasQuery() : IRequest<List<AiPersonaDto>>;

public class GetAllAiPersonasQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAllAiPersonasQuery, List<AiPersonaDto>>
{
    public async Task<List<AiPersonaDto>> Handle(GetAllAiPersonasQuery request, CancellationToken cancellationToken)
    {
        var aiPersonas = await context.AiPersonas.AsNoTracking().Where(x => x.UserId == userContext.UserId).ToListAsync(cancellationToken);

        return mapper.Map<List<AiPersonaDto>>(aiPersonas);
    }
}
