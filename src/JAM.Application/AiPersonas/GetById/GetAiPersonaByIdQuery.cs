using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.GetById;

public record GetAiPersonaByIdQuery(int Id) : IQuery<AiPersonaDto>;

public class GetAiPersonaByIdQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetAiPersonaByIdQuery, AiPersonaDto>
{
    public async Task<AiPersonaDto> Handle(GetAiPersonaByIdQuery request, CancellationToken cancellationToken)
    {
        var aiPersona = await context.AiPersonas
            .AsNoTracking()
            .Include(x => x.AiAnalyses)
            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
            .Select(x => new AiPersonaDto(
                x.Id,
                x.Name,
                x.Description,
                x.Characteristics,
                x.VoiceProfile,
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
            .SingleOrDefaultAsync(cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.Id}' was not found for the current user.");
        }

        return aiPersona;
    }
}
