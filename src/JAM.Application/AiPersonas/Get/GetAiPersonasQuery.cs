using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Get;

public record GetAiPersonasQuery(string? Visibility, string? Status) : IQuery<List<AiPersonaDto>>;

public class GetAiPersonasQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetAiPersonasQuery, List<AiPersonaDto>>
{
    public async Task<List<AiPersonaDto>> Handle(GetAiPersonasQuery request, CancellationToken cancellationToken)
    {
        var q = context.AiPersonas
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId);

        if (!string.IsNullOrWhiteSpace(request.Visibility) &&
            Enum.TryParse<AiPersonaVisibility>(request.Visibility, true, out var visibilityEnum))
        {
            q = q.Where(x => x.Visibility == visibilityEnum);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) &&
            Enum.TryParse<EntityStatus>(request.Status, true, out var statusEnum))
        {
            q = q.Where(x => x.Status == statusEnum);
        }

        var aiPersonas = await q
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
