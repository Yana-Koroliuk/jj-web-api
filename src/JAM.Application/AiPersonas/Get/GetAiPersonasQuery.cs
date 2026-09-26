using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Get;

public record GetAiPersonasQuery() : IQuery<List<AiPersonaDto>>;

public class GetAiPersonasQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetAiPersonasQuery, List<AiPersonaDto>>
{
    public async Task<List<AiPersonaDto>> Handle(GetAiPersonasQuery request, CancellationToken cancellationToken)
    {
        var aiPersonas = await context.AiPersonas
            .AsNoTracking()
            .Include(x => x.AiAnalyses)
            .Where(x => x.UserId == userContext.UserId)
            .Select(x => new AiPersonaDto(
                x.Id,
                x.Name,
                x.Description,
                x.Characteristics,
                x.AvatarSource,
                x.AdoptionCount,
                x.Type.ToString(),
                x.Visibility.ToString(),
                x.Status.ToString(),
                x.AiAnalyses
                .Select(aa => aa.Id)
                .ToList(),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return aiPersonas;
    }
}
